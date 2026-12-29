import Foundation
import Vision

let filename = CommandLine.arguments[1]
let request = VNRecognizeTextRequest()
request.recognitionLevel = .accurate
try VNImageRequestHandler(url: URL(fileURLWithPath: filename)).perform([request])
let lines: [[String: Any]] = (request.results ?? []).compactMap { observation in
    guard let candidate = observation.topCandidates(1).first else { return nil }
    let rect = observation.boundingBox
    return [
        "text": candidate.string,
        "x": rect.minX,
        "y": rect.midY,
        "width": rect.width,
        "height": rect.height
    ]
}
let output = try JSONSerialization.data(withJSONObject: lines, options: [.prettyPrinted, .sortedKeys])
FileHandle.standardOutput.write(output)
