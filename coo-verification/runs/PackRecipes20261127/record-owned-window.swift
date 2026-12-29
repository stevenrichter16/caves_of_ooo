import Foundation
import AppKit
import ScreenCaptureKit
import AVFoundation
import CoreMedia

// Native, live media capture. Never activates an app, changes focus, or captures
// a display. The record command requires an exact WindowServer ID AND owner PID.
NSApplication.shared.setActivationPolicy(.prohibited)

func fail(_ message: String) -> Never {
    fputs(message + "\n", stderr)
    exit(2)
}

let usage = """
Usage:
  record-owned-window list PID
  record-owned-window record PID WINDOW_ID OUTPUT.mp4 SECONDS [FPS]
  record-owned-window record PID WINDOW_ID OUTPUT.mov SECONDS [FPS]

list emits only that process's shareable windows. record requires an exact ID
and owner PID match. Output must not already exist. Duration: 1...60 seconds.
FPS: 1...60 (default 30). Captures the full chosen window at native pixel size,
with even output dimensions for H.264. No cursor, microphone, or system audio.
"""

let args = Array(CommandLine.arguments.dropFirst())
if args.isEmpty || args[0] == "--help" || args[0] == "-h" {
    print(usage)
    exit(0)
}
guard #available(macOS 15.0, *) else { fail("Requires macOS 15+ SCRecordingOutput.") }
guard args.count >= 2, let pid = Int32(args[1]), pid > 0 else { fail(usage) }
let mode = args[0]
guard mode == "list" || mode == "record" else { fail(usage) }
if mode == "list" && args.count != 2 { fail(usage) }

var wantedID: UInt32 = 0
var outputURL: URL? = nil
var seconds: Double = 0
var fps: Int32 = 30
if mode == "record" {
    guard args.count == 5 || args.count == 6,
          let id = UInt32(args[2]), id > 0,
          let duration = Double(args[4]), duration >= 1, duration <= 60 else { fail(usage) }
    wantedID = id
    seconds = duration
    if args.count == 6 {
        guard let requestedFPS = Int32(args[5]), requestedFPS >= 1, requestedFPS <= 60 else { fail(usage) }
        fps = requestedFPS
    }
    outputURL = URL(fileURLWithPath: args[3]).standardizedFileURL
    guard ["mp4", "mov"].contains(outputURL!.pathExtension.lowercased()) else { fail("Use .mp4 or .mov.") }
    guard !FileManager.default.fileExists(atPath: outputURL!.path) else { fail("Refusing to overwrite: " + outputURL!.path) }
    guard FileManager.default.fileExists(atPath: outputURL!.deletingLastPathComponent().path) else { fail("Output directory does not exist.") }
}

@available(macOS 15.0, *)
final class Recorder: NSObject, SCRecordingOutputDelegate, SCStreamDelegate, SCStreamOutput {
    var stream: SCStream?
    var recording: SCRecordingOutput?
    var done = false
    var failure: String?
    var started = false
    var stopping = false
    var completeFrames = 0
    let seconds: Double
    let outputURL: URL
    var identity: [String: Any] = [:]

    init(seconds: Double, outputURL: URL) {
        self.seconds = seconds
        self.outputURL = outputURL
    }

    func recordingOutputDidStartRecording(_ recordingOutput: SCRecordingOutput) {
        DispatchQueue.main.async {
            self.started = true
            print("RECORDING_STARTED pid=\(self.identity["pid"]!) windowID=\(self.identity["windowID"]!)")
            fflush(stdout)
            DispatchQueue.main.asyncAfter(deadline: .now() + self.seconds) { self.stop() }
        }
    }

    func recordingOutput(_ recordingOutput: SCRecordingOutput, didFailWithError error: Error) {
        DispatchQueue.main.async { self.failure = "Recording failed: " + error.localizedDescription; self.done = true }
    }

    func recordingOutputDidFinishRecording(_ recordingOutput: SCRecordingOutput) {
        DispatchQueue.main.async {
            var report = self.identity
            report["recordedDurationSeconds"] = CMTimeGetSeconds(recordingOutput.recordedDuration)
            report["recordedFileSize"] = recordingOutput.recordedFileSize
            report["completeScreenFramesObserved"] = self.completeFrames
            report["output"] = self.outputURL.path
            report["finishedUTC"] = ISO8601DateFormatter().string(from: Date())
            do {
                let data = try JSONSerialization.data(withJSONObject: report, options: [.prettyPrinted, .sortedKeys])
                try data.write(to: self.outputURL.appendingPathExtension("capture.json"), options: .atomic)
                print(String(data: data, encoding: .utf8)!)
            } catch { self.failure = "Capture finished but report could not be saved: " + error.localizedDescription }
            self.done = true
        }
    }

    func stream(_ stream: SCStream, didStopWithError error: Error) {
        DispatchQueue.main.async { self.failure = "Stream stopped: " + error.localizedDescription; self.done = true }
    }

    func stream(_ stream: SCStream, didOutputSampleBuffer sampleBuffer: CMSampleBuffer, of type: SCStreamOutputType) {
        guard type == .screen, CMSampleBufferIsValid(sampleBuffer),
              let entries = CMSampleBufferGetSampleAttachmentsArray(sampleBuffer, createIfNecessary: false) as? [[SCStreamFrameInfo: Any]],
              let raw = entries.first?[.status] as? Int,
              raw == SCFrameStatus.complete.rawValue else { return }
        completeFrames += 1
    }

    func stop() {
        guard !stopping else { return }
        stopping = true
        // stopCapture finalizes SCRecordingOutput; wait for its didFinish delegate.
        stream?.stopCapture { error in
            if let error = error {
                DispatchQueue.main.async { self.failure = "Could not stop capture: " + error.localizedDescription; self.done = true }
            }
        }
    }
}

var finished = false
var failure: String?
var recorder: Recorder?
SCShareableContent.getExcludingDesktopWindows(false, onScreenWindowsOnly: false) { content, error in
    DispatchQueue.main.async {
        guard let content = content else {
            failure = error?.localizedDescription ?? "No shareable content. Check Screen Recording permission."
            finished = true
            return
        }
        let owned = content.windows.filter { $0.owningApplication?.processID == pid }
        if mode == "list" {
            let rows: [[String: Any]] = owned.map { window in
                ["pid": pid, "windowID": window.windowID, "title": window.title ?? "",
                 "applicationName": window.owningApplication?.applicationName ?? "",
                 "onScreen": window.isOnScreen,
                 "widthPoints": window.frame.width, "heightPoints": window.frame.height]
            }
            if let data = try? JSONSerialization.data(withJSONObject: rows, options: [.prettyPrinted, .sortedKeys]) {
                print(String(data: data, encoding: .utf8)!)
            }
            finished = true
            return
        }
        guard let window = owned.first(where: { $0.windowID == wantedID }) else {
            failure = "Exact window \(wantedID) is not owned by PID \(pid), or is unavailable. Refusing fallback."
            finished = true
            return
        }
        guard window.frame.width > 0, window.frame.height > 0 else {
            failure = "Chosen window has no drawable area."
            finished = true
            return
        }
        let filter = SCContentFilter(desktopIndependentWindow: window)
        let scale = Double(filter.pointPixelScale)
        let pixelWidth = Int(ceil(filter.contentRect.width * scale))
        let pixelHeight = Int(ceil(filter.contentRect.height * scale))
        let config = SCStreamConfiguration()
        config.width = max(2, pixelWidth + pixelWidth % 2)
        config.height = max(2, pixelHeight + pixelHeight % 2)
        config.minimumFrameInterval = CMTime(value: 1, timescale: fps)
        config.queueDepth = 6
        config.showsCursor = false
        config.showMouseClicks = false
        config.capturesAudio = false
        config.captureMicrophone = false
        config.captureDynamicRange = .SDR
        config.ignoreShadowsSingleWindow = true
        config.ignoreGlobalClipSingleWindow = true
        config.scalesToFit = false
        config.preservesAspectRatio = true
        let r = Recorder(seconds: seconds, outputURL: outputURL!)
        recorder = r
        r.identity = ["pid": pid, "windowID": wantedID, "title": window.title ?? "",
                      "applicationName": window.owningApplication?.applicationName ?? "",
                      "windowOnScreenAtStart": window.isOnScreen,
                      "widthPoints": window.frame.width, "heightPoints": window.frame.height,
                      "pointPixelScale": scale, "captureWidth": config.width, "captureHeight": config.height,
                      "requestedSeconds": seconds, "requestedMaximumFPS": fps,
                      "codec": "H264", "liveWindowCapture": true, "displayCapture": false,
                      "startedUTC": ISO8601DateFormatter().string(from: Date())]
        let recordingConfig = SCRecordingOutputConfiguration()
        recordingConfig.outputURL = outputURL!
        recordingConfig.videoCodecType = .h264
        recordingConfig.outputFileType = outputURL!.pathExtension.lowercased() == "mov" ? .mov : .mp4
        guard recordingConfig.availableVideoCodecTypes.contains(.h264),
              recordingConfig.availableOutputFileTypes.contains(recordingConfig.outputFileType) else {
            failure = "Requested native codec/container unavailable."
            finished = true
            return
        }
        let recording = SCRecordingOutput(configuration: recordingConfig, delegate: r)
        r.recording = recording
        let stream = SCStream(filter: filter, configuration: config, delegate: r)
        r.stream = stream
        do {
            try stream.addStreamOutput(r, type: .screen, sampleHandlerQueue: .main)
            try stream.addRecordingOutput(recording)
            stream.startCapture { error in
                if let error = error {
                    DispatchQueue.main.async { r.failure = "Could not start capture: " + error.localizedDescription; r.done = true }
                }
            }
        } catch { r.failure = error.localizedDescription; r.done = true }
    }
}

let deadline = Date().addingTimeInterval(mode == "list" ? 25 : seconds + 40)
while !finished && recorder?.done != true && Date() < deadline {
    RunLoop.current.run(until: Date().addingTimeInterval(0.05))
}
if let error = failure ?? recorder?.failure { fail(error) }
if !finished && recorder?.done != true {
    recorder?.stop()
    fail("Timed out waiting for native recording finalization; output is unverified.")
}
if mode == "record" {
    guard recorder?.started == true,
          let attributes = try? FileManager.default.attributesOfItem(atPath: outputURL!.path),
          let size = attributes[.size] as? NSNumber, size.intValue > 0 else { fail("No finalized media was produced.") }
}
