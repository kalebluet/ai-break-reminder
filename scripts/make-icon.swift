import AppKit

let destination = CommandLine.arguments[1]
let sizes = [16, 32, 64, 128, 256, 512, 1024]
for size in sizes {
    let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: size, pixelsHigh: size, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
    let scale = CGFloat(size) / 1024
    let transform = NSAffineTransform()
    transform.scale(by: scale)
    transform.concat()
    NSColor(red: 0.08, green: 0.13, blue: 0.10, alpha: 1).setFill()
    NSBezierPath(roundedRect: NSRect(x: 16, y: 16, width: 992, height: 992), xRadius: 224, yRadius: 224).fill()
    NSColor(red: 0.76, green: 0.88, blue: 0.58, alpha: 1).setStroke()
    let ring = NSBezierPath()
    ring.appendArc(withCenter: NSPoint(x: 512, y: 512), radius: 306, startAngle: 45, endAngle: 360, clockwise: false)
    ring.lineWidth = 19
    ring.lineCapStyle = .round
    ring.stroke()
    NSColor(red: 0.76, green: 0.88, blue: 0.58, alpha: 1).setFill()
    let leaf = NSBezierPath()
    leaf.move(to: NSPoint(x: 355, y: 344))
    leaf.curve(to: NSPoint(x: 686, y: 701), controlPoint1: NSPoint(x: 280, y: 612), controlPoint2: NSPoint(x: 495, y: 702))
    leaf.curve(to: NSPoint(x: 355, y: 344), controlPoint1: NSPoint(x: 738, y: 444), controlPoint2: NSPoint(x: 554, y: 310))
    leaf.fill()
    NSColor(red: 0.08, green: 0.13, blue: 0.10, alpha: 1).setStroke()
    let stem = NSBezierPath()
    stem.move(to: NSPoint(x: 358, y: 338))
    stem.curve(to: NSPoint(x: 592, y: 592), controlPoint1: NSPoint(x: 424, y: 438), controlPoint2: NSPoint(x: 505, y: 522))
    stem.lineWidth = 16
    stem.lineCapStyle = .round
    stem.stroke()
    NSGraphicsContext.restoreGraphicsState()
    let data = bitmap.representation(using: .png, properties: [:])!
    // Each standard icon slot has a 1× and 2× representation.
    if size <= 512 { try data.write(to: URL(fileURLWithPath: "\(destination)/icon_\(size)x\(size).png")) }
    if size >= 32 { try data.write(to: URL(fileURLWithPath: "\(destination)/icon_\(size/2)x\(size/2)@2x.png")) }
}
