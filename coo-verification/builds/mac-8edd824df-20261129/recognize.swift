import Foundation
import Vision
let filename = CommandLine.arguments[1]
let request = VNRecognizeTextRequest()
request.recognitionLevel = .accurate
try VNImageRequestHandler(url: URL(fileURLWithPath: filename)).perform([request])
for line in request.results ?? [] {
    if let candidate = line.topCandidates(1).first {
        print(candidate.string)
    }
}
