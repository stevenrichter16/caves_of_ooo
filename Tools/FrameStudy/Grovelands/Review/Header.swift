// swiftc Header.swift -o /tmp/groveHeader
// Draw only the label outside the two images. Input pixels are not redrawn here.
import AppKit
import Foundation

let command = CommandLine.arguments
guard command.count == 11, let width = Int(command[1]) else {
    fatalError("Header paneWidth title hour zone position tick frame before after destination")
}
let small = width < 1100
let gap = 6
let height = small ? 86 : 112
let total = width * 2 + gap
let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: total, pixelsHigh: height,
    bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
    colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
let context = NSGraphicsContext(bitmapImageRep: bitmap)!
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = context
let ink = NSColor(srgbRed: 0.052, green: 0.101, blue: 0.093, alpha: 1)
let sun = NSColor(srgbRed: 1, green: 0.799, blue: 0.426, alpha: 1)
let leaf = NSColor(srgbRed: 0.59, green: 0.804, blue: 0.69, alpha: 1)
let paper = NSColor(srgbRed: 0.939, green: 0.927, blue: 0.828, alpha: 1)
ink.setFill()
NSRect(x: 0,y: 0,width: total,height: height).fill()

func title(_ text: String, x: Int, right: Bool, y: Int, size: CGFloat, color: NSColor, display: Bool = false) {
    let body: NSFont = display ? NSFont(name: "Baskerville-SemiBold", size: size) ?? .systemFont(ofSize: size, weight: .semibold)
                               : .monospacedSystemFont(ofSize: size, weight: .medium)
    let label = NSAttributedString(string: text, attributes: [.font:body, .foregroundColor:color])
    let xx = CGFloat(x) - (right ? label.size().width : 0)
    label.draw(at: NSPoint(x:xx,y:CGFloat(y)))
}
let inset = small ? 18 : 30
for i in 0...1 {
    let x = i * (width+gap), margin = x+width-inset
    let side = i == 0 ? "BEFORE" : "SECOND WALK"
    let detail = small ? "CROP   /   1×" : "1920 × 1080   /   1×"
    title(command[2]+"   ·   "+command[3], x:x+inset, right:false, y:small ? 35 : 46,
          size:small ? 27 : 41, color:paper, display:true)
    title(side+"   "+command[8+i], x:margin, right:true, y:small ? 43 : 58,
          size:small ? 14 : 22, color:i == 0 ? leaf : sun)
    title("\(command[4])   /   \(command[5])   /   tick \(command[6])   /   f \(command[7])",
          x:x+inset, right:false, y:small ? 12 : 17, size:small ? 13 : 19, color:leaf)
    title(detail, x:margin, right:true, y:small ? 12 : 17, size:small ? 12 : 19, color:leaf)
}
NSGraphicsContext.restoreGraphicsState()
let data = bitmap.representation(using: .png,properties: [:])!
try data.write(to: URL(fileURLWithPath: command[10]),options:.withoutOverwriting)
