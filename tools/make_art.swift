// Draws the game's generated textures: Bangla shop signboards, shelves of goods and a
// rain-streak grime map for building walls. Bangla is set with the system's Kohinoor Bangla
// font through CoreText, which shapes the conjuncts properly.
//
// Run on a Mac from the repository root:  swift tools/make_art.swift
// Writes PNGs to Assets/Textures/generated/.

import AppKit

let out = URL(fileURLWithPath: "Assets/Textures/generated", isDirectory: true)
try FileManager.default.createDirectory(at: out, withIntermediateDirectories: true)

var rng = SystemRandomNumberGenerator()
struct Seeded: RandomNumberGenerator {
    var state: UInt64
    mutating func next() -> UInt64 {
        state &+= 0x9E3779B97F4A7C15
        var z = state
        z = (z ^ (z >> 30)) &* 0xBF58476D1CE4E5B9
        z = (z ^ (z >> 27)) &* 0x94D049BB133111EB
        return z ^ (z >> 31)
    }
}
var random = Seeded(state: 2024)
func r(_ a: CGFloat, _ b: CGFloat) -> CGFloat { a + CGFloat(Double.random(in: 0..<1, using: &random)) * (b - a) }

func rgb(_ hex: UInt32, _ alpha: CGFloat = 1) -> NSColor {
    NSColor(srgbRed: CGFloat((hex >> 16) & 0xff) / 255, green: CGFloat((hex >> 8) & 0xff) / 255,
            blue: CGFloat(hex & 0xff) / 255, alpha: alpha)
}

func save(_ name: String, width: Int, height: Int, draw: (CGContext) -> Void) {
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: width, pixelsHigh: height, bitsPerSample: 8,
                               samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB,
                               bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState()
    let context = NSGraphicsContext(bitmapImageRep: rep)!
    NSGraphicsContext.current = context
    draw(context.cgContext)
    context.flushGraphics()
    NSGraphicsContext.restoreGraphicsState()
    try! rep.representation(using: .png, properties: [:])!.write(to: out.appendingPathComponent("\(name).png"))
    print("wrote \(name).png")
}

func bangla(_ size: CGFloat, bold: Bool = true) -> NSFont {
    let name = bold ? "KohinoorBangla-Bold" : "KohinoorBangla-Medium"
    return NSFont(name: name, size: size) ?? NSFont.systemFont(ofSize: size, weight: bold ? .bold : .medium)
}

/// Draws `text` centred in `rect`, shrinking it until it fits on one line.
func centred(_ text: String, in rect: CGRect, font: NSFont, color: NSColor, shadow: Bool = false) {
    var f = font
    var attrs: [NSAttributedString.Key: Any] = [.font: f, .foregroundColor: color]
    var size = (text as NSString).size(withAttributes: attrs)
    while size.width > rect.width && f.pointSize > 10 {
        f = NSFont(descriptor: f.fontDescriptor, size: f.pointSize - 2) ?? f
        attrs[.font] = f
        size = (text as NSString).size(withAttributes: attrs)
    }
    if shadow {
        let s = NSShadow()
        s.shadowColor = NSColor(white: 0, alpha: 0.45)
        s.shadowOffset = NSSize(width: 3, height: -3)
        s.shadowBlurRadius = 2
        attrs[.shadow] = s
    }
    let origin = CGPoint(x: rect.midX - size.width / 2, y: rect.midY - size.height / 2)
    (text as NSString).draw(at: origin, withAttributes: attrs)
}

/// Sun fade, dust and rust: makes a fresh flat sign look years old.
func weather(_ c: CGContext, _ w: CGFloat, _ h: CGFloat) {
    for _ in 0..<1400 {
        c.setFillColor(NSColor(white: r(0, 1) < 0.5 ? 0 : 1, alpha: r(0.02, 0.07)).cgColor)
        let s = r(1, 6)
        c.fill(CGRect(x: r(0, w), y: r(0, h), width: s, height: s))
    }
    for _ in 0..<Int(r(3, 9)) {
        let x = r(0, w)
        let top = r(h * 0.3, h)
        let grad = CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(),
                              colors: [rgb(0x5a3a1c, r(0.15, 0.35)).cgColor, rgb(0x5a3a1c, 0).cgColor] as CFArray,
                              locations: [0, 1])!
        c.saveGState()
        c.clip(to: CGRect(x: x, y: 0, width: r(3, 10), height: top))
        c.drawLinearGradient(grad, start: CGPoint(x: x, y: top), end: CGPoint(x: x, y: top - r(30, 120)), options: [])
        c.restoreGState()
    }
    let fade = CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(),
                          colors: [NSColor(white: 1, alpha: 0.12).cgColor, NSColor(white: 1, alpha: 0).cgColor] as CFArray,
                          locations: [0, 1])!
    c.drawLinearGradient(fade, start: CGPoint(x: 0, y: h), end: CGPoint(x: 0, y: h * 0.4), options: [])
}

// ------------------------------------------------------------------ signboards
// Generic Dhaka shop names (not real businesses) with a typical tag line.
let signs: [(name: String, tag: String, bg: UInt32, fg: UInt32, accent: UInt32)] = [
    ("মায়ের দোয়া স্টোর", "এখানে সকল প্রকার মুদি মালামাল পাওয়া যায়", 0xc8102e, 0xffffff, 0xffd200),
    ("চা স্টল", "গরম চা • বিস্কুট • পান", 0x0a7d3b, 0xffffff, 0xffe066),
    ("নিউ মডেল ফার্মেসী", "সকল প্রকার ঔষধ পাওয়া যায়", 0x1b5fbf, 0xffffff, 0xe8f2ff),
    ("মোবাইল সার্ভিসিং সেন্টার", "ফ্লেক্সিলোড • বিকাশ • রিচার্জ", 0xffd200, 0x1a1a1a, 0xc8102e),
    ("বিসমিল্লাহ হোটেল এন্ড রেস্টুরেন্ট", "বিরিয়ানি • তেহারি • ভাত", 0x7a1f1f, 0xffe9a8, 0xffd200),
    ("ভাই ভাই ট্রেডার্স", "হার্ডওয়্যার ও ইলেকট্রিক", 0x13294b, 0xffffff, 0xff7a1a),
    ("রহমান টেইলার্স", "এখানে যত্ন সহকারে কাপড় সেলাই করা হয়", 0xf4efe1, 0x9b1b30, 0x1d4e89),
    ("ফল বিতান", "দেশি ও বিদেশি ফল", 0xff7a1a, 0xffffff, 0x0a7d3b),
    ("ঢাকা ক্লথ স্টোর", "শাড়ি • লুঙ্গি • থ্রি-পিস", 0x6b2d8f, 0xffffff, 0xffd200),
    ("মিষ্টি ঘর", "রসগোল্লা • চমচম • দই", 0xf7e7c6, 0xa0161f, 0x7a4a12),
    ("স্টুডিও ছবিঘর", "ছবি তোলা হয় • ফটোকপি", 0x111111, 0xffd200, 0xffffff),
    ("জনতা জেনারেল স্টোর", "চাল • ডাল • তেল • চিনি", 0x00838f, 0xffffff, 0xffd200),
    ("নিউ ঢাকা ইলেকট্রনিক্স", "ফ্যান • লাইট • সুইচ", 0x263238, 0x4fc3f7, 0xffd200),
    ("আল-আমিন বেকারি", "পাউরুটি • কেক • বিস্কুট", 0xfff3d6, 0x8d3b12, 0xc8102e),
    ("সেলুন স্টাইল", "চুল কাটা • সেভ", 0x0d47a1, 0xffffff, 0xff5c8a),
    ("মা ফার্নিচার", "খাট • আলমারি • টেবিল", 0x5d4037, 0xffe0b2, 0xffd200),
]

// all sixteen signs go in one atlas, one 1024x256 strip each, top to bottom
save("signs", width: 1024, height: 4096) { c in
    for (i, s) in signs.enumerated() {
        let w: CGFloat = 1024, h: CGFloat = 256
        c.saveGState()
        c.translateBy(x: 0, y: 4096 - CGFloat(i + 1) * h)
        c.clip(to: CGRect(x: 0, y: 0, width: w, height: h))
        c.setFillColor(rgb(s.bg).cgColor)
        c.fill(CGRect(x: 0, y: 0, width: w, height: h))
        // painted border and a thin inner line, like a flex print stretched on a frame
        c.setStrokeColor(rgb(s.accent).cgColor)
        c.setLineWidth(10)
        c.stroke(CGRect(x: 12, y: 12, width: w - 24, height: h - 24))
        c.setLineWidth(3)
        c.stroke(CGRect(x: 28, y: 28, width: w - 56, height: h - 56))
        centred(s.name, in: CGRect(x: 50, y: 92, width: w - 100, height: 130), font: bangla(108), color: rgb(s.fg), shadow: true)
        c.setFillColor(rgb(s.accent).cgColor)
        c.fill(CGRect(x: 60, y: 30, width: w - 120, height: 56))
        centred(s.tag, in: CGRect(x: 70, y: 30, width: w - 140, height: 56), font: bangla(38, bold: false), color: rgb(s.bg))
        weather(c, w, h)
        c.restoreGState()
    }
}

// ------------------------------------------------------------------ goods on shelves
// Rows of packets, bottles and tins as seen in a corner shop, drawn to be tiled on shelves.
let packetColors: [UInt32] = [0xc62828, 0xf9c22e, 0x2e7d32, 0x1565c0, 0xef6c00, 0x6a1b9a, 0xf5f0e6, 0x6d4c41,
                              0x00838f, 0xad1457, 0x9e9d24, 0x283593, 0x8d6e63, 0x455a64, 0xb71c1c, 0xe0c9a6]
save("goods", width: 1024, height: 1024) { c in
    c.setFillColor(rgb(0x3b2a1a).cgColor)
    c.fill(CGRect(x: 0, y: 0, width: 1024, height: 1024))
    let rows = 4
    for row in 0..<rows {
        let y0 = CGFloat(row) * 256
        c.setFillColor(rgb(0x8a6a44).cgColor)
        c.fill(CGRect(x: 0, y: y0, width: 1024, height: 18))
        var x: CGFloat = 4
        while x < 1020 {
            let kind = Int(r(0, 3))
            let col = rgb(packetColors[Int(r(0, CGFloat(packetColors.count)))])
            let w = kind == 1 ? r(26, 40) : r(44, 86)
            let h = kind == 1 ? r(140, 210) : kind == 0 ? r(120, 220) : r(70, 120)
            let rect = CGRect(x: x, y: y0 + 18, width: min(w, 1020 - x), height: h)
            if kind == 1 {
                // bottle: body, shoulder and cap
                c.setFillColor(col.withAlphaComponent(0.85).cgColor)
                c.fill(CGRect(x: rect.minX, y: rect.minY, width: rect.width, height: rect.height * 0.72))
                c.fill(CGRect(x: rect.midX - rect.width * 0.2, y: rect.minY, width: rect.width * 0.4, height: rect.height * 0.92))
                c.setFillColor(rgb(0xeeeeee).cgColor)
                c.fill(CGRect(x: rect.minX + 3, y: rect.minY + rect.height * 0.25, width: rect.width - 6, height: rect.height * 0.22))
            } else {
                c.setFillColor(col.cgColor)
                c.fill(rect)
                // label band and a highlight so each pack reads as a pack
                c.setFillColor(NSColor(white: 1, alpha: 0.75).cgColor)
                c.fill(CGRect(x: rect.minX + 5, y: rect.minY + rect.height * r(0.35, 0.6), width: rect.width - 10, height: rect.height * 0.16))
                c.setFillColor(NSColor(white: 1, alpha: 0.18).cgColor)
                c.fill(CGRect(x: rect.minX + 3, y: rect.minY, width: 6, height: rect.height))
                c.setFillColor(NSColor(white: 0, alpha: 0.25).cgColor)
                c.fill(CGRect(x: rect.maxX - 5, y: rect.minY, width: 5, height: rect.height))
            }
            x += rect.width + r(2, 8)
        }
        // the shelf above shades the back of each row
        let shade = CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(),
                               colors: [NSColor(white: 0, alpha: 0.45).cgColor, NSColor(white: 0, alpha: 0).cgColor] as CFArray,
                               locations: [0, 1])!
        c.drawLinearGradient(shade, start: CGPoint(x: 0, y: y0 + 256), end: CGPoint(x: 0, y: y0 + 150), options: [])
    }
}

// ------------------------------------------------------------------ wall grime
// A greyscale detail map (mid-grey = no change) of monsoon streaks and damp at the foot of walls.
save("grime", width: 512, height: 1024) { c in
    c.setFillColor(NSColor(white: 0.5, alpha: 1).cgColor)
    c.fill(CGRect(x: 0, y: 0, width: 512, height: 1024))
    for _ in 0..<70 {
        let x = r(0, 512)
        let top = r(100, 1024)
        let len = r(80, 600)
        let width = r(3, 26)
        let grad = CGGradient(colorsSpace: CGColorSpaceCreateDeviceGray(),
                              colors: [NSColor(white: 0.18, alpha: r(0.25, 0.6)).cgColor, NSColor(white: 0.18, alpha: 0).cgColor] as CFArray,
                              locations: [0, 1])!
        c.saveGState()
        c.clip(to: CGRect(x: x, y: top - len, width: width, height: len))
        c.drawLinearGradient(grad, start: CGPoint(x: x, y: top), end: CGPoint(x: x, y: top - len), options: [])
        c.restoreGState()
    }
    let damp = CGGradient(colorsSpace: CGColorSpaceCreateDeviceGray(),
                          colors: [NSColor(white: 0.2, alpha: 0.55).cgColor, NSColor(white: 0.2, alpha: 0).cgColor] as CFArray,
                          locations: [0, 1])!
    c.drawLinearGradient(damp, start: CGPoint(x: 0, y: 0), end: CGPoint(x: 0, y: 140), options: [])
    for _ in 0..<5000 {
        c.setFillColor(NSColor(white: r(0, 1) < 0.5 ? 0.3 : 0.7, alpha: 0.12).cgColor)
        let s = r(1, 4)
        c.fill(CGRect(x: r(0, 512), y: r(0, 1024), width: s, height: s))
    }
}

// ------------------------------------------------------------------ awning stripes
save("awning", width: 512, height: 512) { c in
    let pairs: [(UInt32, UInt32)] = [(0xc8102e, 0xf4efe1), (0x0a7d3b, 0xf4efe1), (0x1b5fbf, 0xf4efe1), (0xff7a1a, 0xfff3d6)]
    for (i, p) in pairs.enumerated() {
        let y0 = CGFloat(i) * 128
        for k in 0..<8 {
            c.setFillColor(rgb(k % 2 == 0 ? p.0 : p.1).cgColor)
            c.fill(CGRect(x: CGFloat(k) * 64, y: y0, width: 64, height: 128))
        }
    }
    weather(c, 512, 512)
}

// ------------------------------------------------------------------ laundry
// Eight cloths side by side: saris, a checked lungi, gamchha and plain shirts.
save("cloth", width: 512, height: 256) { c in
    let base: [UInt32] = [0xd81b60, 0x1e88e5, 0x2e7d32, 0xfdd835, 0x6a1b9a, 0xff7043, 0xffffff, 0x00897b]
    for k in 0..<8 {
        let x0 = CGFloat(k) * 64
        c.setFillColor(rgb(base[k]).cgColor)
        c.fill(CGRect(x: x0, y: 0, width: 64, height: 256))
        switch k % 4 {
        case 0: // sari border
            c.setFillColor(rgb(0xffd200).cgColor)
            c.fill(CGRect(x: x0, y: 0, width: 64, height: 22))
            c.fill(CGRect(x: x0 + 52, y: 0, width: 12, height: 256))
        case 1: // lungi checks
            c.setFillColor(NSColor(white: 1, alpha: 0.35).cgColor)
            for i in stride(from: 0, to: 256, by: 24) { c.fill(CGRect(x: x0, y: CGFloat(i), width: 64, height: 6)) }
            for i in stride(from: 0, to: 64, by: 16) { c.fill(CGRect(x: x0 + CGFloat(i), y: 0, width: 5, height: 256)) }
        case 2: // gamchha stripes
            c.setFillColor(rgb(0xc8102e).cgColor)
            for i in stride(from: 0, to: 256, by: 32) { c.fill(CGRect(x: x0, y: CGFloat(i), width: 64, height: 10)) }
        default:
            break
        }
        c.setFillColor(NSColor(white: 0, alpha: 0.12).cgColor)
        c.fill(CGRect(x: x0, y: 0, width: 3, height: 256))
    }
}

// ------------------------------------------------------------------ krishnachura foliage card
// Feathery leaflets and clusters of scarlet flowers on a transparent ground, for alpha-clipped
// leaf cards. Drawn to fill the card's middle so its square edge never shows.
save("flametree", width: 512, height: 512) { c in
    c.clear(CGRect(x: 0, y: 0, width: 512, height: 512))
    func inBlob(_ x: CGFloat, _ y: CGFloat) -> Bool {
        let dx = (x - 256) / 230, dy = (y - 256) / 200
        return dx * dx + dy * dy < 1
    }
    let greens: [UInt32] = [0x3f6b2a, 0x4f7f30, 0x2f5a22, 0x5d8c3a]
    for _ in 0..<1500 {
        let x = r(20, 492), y = r(20, 492)
        if !inBlob(x, y) { continue }
        c.saveGState()
        c.translateBy(x: x, y: y)
        c.rotate(by: r(0, .pi * 2))
        c.setFillColor(rgb(greens[Int(r(0, 4))]).cgColor)
        c.fillEllipse(in: CGRect(x: -9, y: -3, width: 18, height: 6))
        c.restoreGState()
    }
    let reds: [UInt32] = [0xe8361d, 0xd42a14, 0xf2541c, 0xc81e12, 0xff6a2a]
    for _ in 0..<70 {
        let cx = r(40, 472), cy = r(60, 472)
        if !inBlob(cx, cy) { continue }
        let n = Int(r(6, 14))
        for _ in 0..<n {
            let x = cx + r(-26, 26), y = cy + r(-20, 20)
            let col = rgb(reds[Int(r(0, 5))])
            // five petals round a yellow eye
            for p in 0..<5 {
                let a = CGFloat(p) / 5 * .pi * 2 + r(0, 0.5)
                c.setFillColor(col.cgColor)
                c.fillEllipse(in: CGRect(x: x + cos(a) * 5 - 5, y: y + sin(a) * 5 - 5, width: 10, height: 10))
            }
            c.setFillColor(rgb(0xffc63a).cgColor)
            c.fillEllipse(in: CGRect(x: x - 2, y: y - 2, width: 4, height: 4))
        }
    }
}

// ------------------------------------------------------------------ rickshaw puller's lungi
// A classic Bangladeshi checked lungi: deep blue and green squares crossed by thin white and
// maroon stripes, woven (warp and weft both show), a little faded by the sun.
save("lungi", width: 512, height: 512) { c in
    c.setFillColor(rgb(0x1f3f73).cgColor)
    c.fill(CGRect(x: 0, y: 0, width: 512, height: 512))
    // the check repeats four times across the texture
    let bands: [(CGFloat, CGFloat, UInt32, CGFloat)] = [
        (0, 52, 0x2a6a4a, 0.55), (52, 6, 0xf1ede2, 0.9), (64, 10, 0x7a1f2b, 0.8),
        (80, 4, 0xf1ede2, 0.9), (96, 22, 0x14284d, 0.6),
    ]
    for repeatIndex in 0..<4 {
        let o = CGFloat(repeatIndex) * 128
        for (start, width, colour, alpha) in bands {
            c.setFillColor(rgb(colour, alpha).cgColor)
            c.fill(CGRect(x: o + start, y: 0, width: width, height: 512))
            c.fill(CGRect(x: 0, y: o + start, width: 512, height: width))
        }
    }
    // weave: fine diagonal twill lines
    c.setStrokeColor(NSColor(white: 0, alpha: 0.08).cgColor)
    c.setLineWidth(1)
    var x: CGFloat = -512
    while x < 512 {
        c.move(to: CGPoint(x: x, y: 0)); c.addLine(to: CGPoint(x: x + 512, y: 512))
        x += 3
    }
    c.strokePath()
    // sun fade
    for _ in 0..<60 {
        c.setFillColor(NSColor(white: 1, alpha: r(0.02, 0.05)).cgColor)
        c.fillEllipse(in: CGRect(x: r(-60, 512), y: r(-60, 512), width: r(40, 160), height: r(40, 160)))
    }
}

// ------------------------------------------------------------------ rickshaw art
// Hand-painted rickshaw panels in the Dhaka style: big stylised flowers with layered petals and
// leaves, bold yellow and green borders, and a scalloped fringe.

func flower(_ c: CGContext, _ x: CGFloat, _ y: CGFloat, _ radius: CGFloat, petals: Int, colours: [UInt32]) {
    // leaves behind the flower
    for i in 0..<4 {
        let a = CGFloat(i) / 4 * .pi * 2 + .pi / 4
        c.saveGState()
        c.translateBy(x: x + cos(a) * radius * 0.95, y: y + sin(a) * radius * 0.95)
        c.rotate(by: a)
        c.setFillColor(rgb(0x1f8a3a).cgColor)
        c.fillEllipse(in: CGRect(x: -radius * 0.55, y: -radius * 0.22, width: radius * 1.1, height: radius * 0.44))
        c.setStrokeColor(rgb(0x0d4f1f).cgColor)
        c.setLineWidth(max(2, radius * 0.04))
        c.move(to: CGPoint(x: -radius * 0.5, y: 0)); c.addLine(to: CGPoint(x: radius * 0.5, y: 0))
        c.strokePath()
        c.restoreGState()
    }
    // rings of petals, darker outside to lighter inside
    for (ring, colour) in colours.enumerated() {
        let r = radius * (1 - CGFloat(ring) * 0.26)
        for i in 0..<petals {
            let a = (CGFloat(i) + (ring % 2 == 0 ? 0 : 0.5)) / CGFloat(petals) * .pi * 2
            c.saveGState()
            c.translateBy(x: x + cos(a) * r * 0.5, y: y + sin(a) * r * 0.5)
            c.rotate(by: a)
            c.setFillColor(rgb(colour).cgColor)
            c.fillEllipse(in: CGRect(x: -r * 0.5, y: -r * 0.22, width: r, height: r * 0.44))
            c.setStrokeColor(NSColor(white: 0, alpha: 0.35).cgColor)
            c.setLineWidth(max(1.5, r * 0.02))
            c.strokeEllipse(in: CGRect(x: -r * 0.5, y: -r * 0.22, width: r, height: r * 0.44))
            c.restoreGState()
        }
    }
    c.setFillColor(rgb(0xffd21f).cgColor)
    c.fillEllipse(in: CGRect(x: x - radius * 0.2, y: y - radius * 0.2, width: radius * 0.4, height: radius * 0.4))
    c.setFillColor(rgb(0x7a1a10).cgColor)
    for i in 0..<10 {
        let a = CGFloat(i) / 10 * .pi * 2
        c.fillEllipse(in: CGRect(x: x + cos(a) * radius * 0.12 - 3, y: y + sin(a) * radius * 0.12 - 3, width: 6, height: 6))
    }
}

func bands(_ c: CGContext, _ rect: CGRect, _ colours: [(UInt32, CGFloat)], vertical: Bool, fromEnd: Bool) {
    var o: CGFloat = 0
    for (colour, w) in colours {
        c.setFillColor(rgb(colour).cgColor)
        if vertical {
            c.fill(CGRect(x: fromEnd ? rect.maxX - o - w : rect.minX + o, y: rect.minY, width: w, height: rect.height))
        } else {
            c.fill(CGRect(x: rect.minX, y: fromEnd ? rect.maxY - o - w : rect.minY + o, width: rect.width, height: w))
        }
        o += w
    }
}

let border: [(UInt32, CGFloat)] = [(0x1f8a3a, 22), (0xffd21f, 26), (0x1f8a3a, 8), (0xffffff, 6)]

// Hood: left half is the side of the hood (flower), right half the top and the rest.
// CoreGraphics' origin is the bottom left, which is also the bottom of the texture in Unity.
func hood(_ name: String, _ base: UInt32) {
save(name, width: 1024, height: 512) { c in
    c.setFillColor(rgb(base).cgColor)
    c.fill(CGRect(x: 0, y: 0, width: 1024, height: 512))
    // side: border along the bottom and the front (right) edge, fringe at the bottom
    let side = CGRect(x: 0, y: 0, width: 512, height: 512)
    flower(c, 250, 290, 140, petals: 10, colours: [0xb3121b, 0xf04a3a, 0xff8a6a])
    flower(c, 430, 430, 55, petals: 8, colours: [0x2b4fd0, 0x4f8ef0])
    flower(c, 80, 450, 45, petals: 8, colours: [0xff9a1f, 0xffd21f])
    flower(c, 90, 140, 50, petals: 8, colours: [0xc51a8a, 0xf06ac0])
    bands(c, side, border, vertical: false, fromEnd: false)
    bands(c, side, border, vertical: true, fromEnd: true)
    // fringe: scallops along the very bottom
    for i in 0..<16 {
        let x = CGFloat(i) * 32
        c.setFillColor(rgb(i % 2 == 0 ? 0xffd21f : 0x1f8a3a).cgColor)
        c.fillEllipse(in: CGRect(x: x, y: -14, width: 32, height: 30))
    }
    // top: red with green and yellow stripes across
    let top = CGRect(x: 512, y: 0, width: 512, height: 512)
    for i in 0..<5 {
        let y = 40 + CGFloat(i) * 100
        c.setFillColor(rgb(0x1f8a3a).cgColor); c.fill(CGRect(x: top.minX, y: y, width: 512, height: 14))
        c.setFillColor(rgb(0xffd21f).cgColor); c.fill(CGRect(x: top.minX, y: y + 14, width: 512, height: 8))
    }
    // vinyl sheen streaks
    for _ in 0..<20 {
        c.setFillColor(NSColor(white: 1, alpha: r(0.03, 0.07)).cgColor)
        c.fill(CGRect(x: r(0, 1024), y: 0, width: r(4, 18), height: 512))
    }
}
}

hood("rickshaw_hood", 0xd01f1f)
// the rivals' hoods: the same painting on the other colours Dhaka's hoods come in
for (name, base) in [("blue", UInt32(0x1f45c0)), ("black", 0x1c1a1a), ("purple", 0x6a1fb0),
                     ("orange", 0xe8701a), ("teal", 0x0f7f86), ("pink", 0xd0287f)] {
    hood("rickshaw_hood_\(name)", base)
}

// Body: left half the yellow side panels with flowers, right half the painted green back panel.
save("rickshaw_body", width: 1024, height: 512) { c in
    c.setFillColor(rgb(0xf6c21a).cgColor)
    c.fill(CGRect(x: 0, y: 0, width: 512, height: 512))
    let flowers: [UInt32] = [0xd01f1f, 0x2b4fd0, 0xc51a8a, 0xff7a1f]
    for i in 0..<4 {
        flower(c, 70 + CGFloat(i) * 125, 256, 52, petals: 8, colours: [flowers[i], 0xffffff])
    }
    bands(c, CGRect(x: 0, y: 0, width: 512, height: 512), [(0xd01f1f, 26), (0x1f8a3a, 12)], vertical: false, fromEnd: false)
    bands(c, CGRect(x: 0, y: 0, width: 512, height: 512), [(0xd01f1f, 26), (0x1f8a3a, 12)], vertical: false, fromEnd: true)
    // back panel
    c.setFillColor(rgb(0x1f8a3a).cgColor)
    c.fill(CGRect(x: 512, y: 0, width: 512, height: 512))
    c.setFillColor(rgb(0x0f5a2a).cgColor)
    c.fill(CGRect(x: 560, y: 60, width: 416, height: 392))
    flower(c, 768, 256, 150, petals: 12, colours: [0xd01f1f, 0xf04a3a, 0xffd0a0])
    flower(c, 610, 420, 45, petals: 8, colours: [0xffd21f, 0xffffff])
    flower(c, 926, 420, 45, petals: 8, colours: [0xffd21f, 0xffffff])
    flower(c, 610, 92, 45, petals: 8, colours: [0x2b4fd0, 0xffffff])
    flower(c, 926, 92, 45, petals: 8, colours: [0x2b4fd0, 0xffffff])
    bands(c, CGRect(x: 512, y: 0, width: 512, height: 512), [(0xffd21f, 20), (0xd01f1f, 10)], vertical: true, fromEnd: false)
    bands(c, CGRect(x: 512, y: 0, width: 512, height: 512), [(0xffd21f, 20), (0xd01f1f, 10)], vertical: true, fromEnd: true)
}

// The puller's gamchha: a red cotton towel with a white check, tied round the head.
save("gamchha", width: 256, height: 256) { c in
    c.setFillColor(rgb(0xc8202a).cgColor)
    c.fill(CGRect(x: 0, y: 0, width: 256, height: 256))
    for i in 0..<4 {
        let o = CGFloat(i) * 64
        c.setFillColor(NSColor(white: 1, alpha: 0.75).cgColor)
        c.fill(CGRect(x: o + 26, y: 0, width: 6, height: 256))
        c.fill(CGRect(x: 0, y: o + 26, width: 256, height: 6))
        c.setFillColor(rgb(0x7a0f18, 0.6).cgColor)
        c.fill(CGRect(x: o + 40, y: 0, width: 10, height: 256))
        c.fill(CGRect(x: 0, y: o + 40, width: 256, height: 10))
    }
}

// ------------------------------------------------------------------ Khilgaon street
// Painted kerb stones: alternating yellow and black blocks, worn at the edges.
save("kerb_stripes", width: 256, height: 64) { c in
    c.setFillColor(rgb(0xf2c21b).cgColor); c.fill(CGRect(x: 0, y: 0, width: 128, height: 64))
    c.setFillColor(rgb(0x1c1c1c).cgColor); c.fill(CGRect(x: 128, y: 0, width: 128, height: 64))
    for _ in 0..<160 {
        c.setFillColor(NSColor(white: r(0.4, 0.7), alpha: r(0.15, 0.4)).cgColor)
        c.fillEllipse(in: CGRect(x: r(0, 256), y: r(0, 64), width: r(2, 9), height: r(2, 6)))
    }
    c.setFillColor(NSColor(white: 0.55, alpha: 0.5).cgColor)
    c.fill(CGRect(x: 126, y: 0, width: 4, height: 64)); c.fill(CGRect(x: 0, y: 0, width: 3, height: 64))
}

// Leafy canopy card (rain trees, mahogany) and a lower, denser hedge card, both on transparent.
func foliageCard(_ name: String, leaves: Int, size: CGFloat, greens: [UInt32], blob: (CGFloat, CGFloat)) {
    save(name, width: 512, height: 512) { c in
        c.clear(CGRect(x: 0, y: 0, width: 512, height: 512))
        for i in 0..<leaves {
            let x = r(16, 496), y = r(16, 496)
            let dx = (x - 256) / blob.0, dy = (y - 256) / blob.1
            if dx * dx + dy * dy > 1 { continue }
            c.saveGState()
            c.translateBy(x: x, y: y)
            c.rotate(by: r(0, .pi * 2))
            // lighter leaves towards the top, where the sun hits
            let shade = greens[min(greens.count - 1, Int(r(0, CGFloat(greens.count)) * (0.6 + 0.4 * (1 - y / 512))))]
            c.setFillColor(rgb(shade).cgColor)
            let w = size * r(0.8, 1.25)
            c.fillEllipse(in: CGRect(x: -w, y: -w * 0.42, width: w * 2, height: w * 0.84))
            if i % 3 == 0 {
                c.setStrokeColor(NSColor(white: 0, alpha: 0.25).cgColor)
                c.setLineWidth(1)
                c.move(to: CGPoint(x: -w, y: 0)); c.addLine(to: CGPoint(x: w, y: 0)); c.strokePath()
            }
            c.restoreGState()
        }
    }
}
foliageCard("leaves", leaves: 2600, size: 13, greens: [0x8fbf4a, 0x6fa23a, 0x4f8a2e, 0x3a6e24, 0x2b5a1c], blob: (238, 222))
foliageCard("hedge", leaves: 3200, size: 9, greens: [0x9ccb52, 0x79b043, 0x5a9634, 0x3f7a28, 0x2e6420], blob: (250, 240))

// Fruit stall goods: a heaped tray of oranges (left) and hanging banana bunches (right).
save("fruit", width: 1024, height: 512) { c in
    c.setFillColor(rgb(0x6b4a2a).cgColor); c.fill(CGRect(x: 0, y: 0, width: 512, height: 512))
    for row in 0..<14 {
        for col in 0..<14 {
            let x = CGFloat(col) * 37 + (row % 2 == 0 ? 0 : 18) + r(-4, 4), y = CGFloat(row) * 37 + r(-4, 4)
            let colour = [0xf28a1a, 0xf59a22, 0xe9761a, 0xf6b030][Int(r(0, 4))] as UInt32
            c.setFillColor(rgb(colour).cgColor)
            c.fillEllipse(in: CGRect(x: x, y: y, width: 38, height: 38))
            c.setFillColor(NSColor(white: 1, alpha: 0.35).cgColor)
            c.fillEllipse(in: CGRect(x: x + 9, y: y + 22, width: 10, height: 8))
            c.setFillColor(rgb(0x3d6e1e).cgColor)
            c.fillEllipse(in: CGRect(x: x + 17, y: y + 17, width: 4, height: 4))
        }
    }
    c.setFillColor(rgb(0x2a4a2a).cgColor); c.fill(CGRect(x: 512, y: 0, width: 512, height: 512))
    for bunch in 0..<4 {
        let bx = 560 + CGFloat(bunch) * 118
        c.setFillColor(rgb(0x4a3a1a).cgColor)
        c.fill(CGRect(x: bx + 40, y: 20, width: 10, height: 470))
        for tier in 0..<7 {
            for k in 0..<6 {
                let y = 60 + CGFloat(tier) * 62 + r(-6, 6)
                c.saveGState()
                c.translateBy(x: bx + 45, y: y)
                c.rotate(by: (CGFloat(k) - 2.5) * 0.22)
                c.setFillColor(rgb(tier < 2 ? 0xb9c93a : 0xf3d23a).cgColor)
                c.fillEllipse(in: CGRect(x: -9, y: -55, width: 18, height: 60))
                c.setFillColor(rgb(0x3a2a10).cgColor)
                c.fillEllipse(in: CGRect(x: -3, y: -58, width: 6, height: 6))
                c.restoreGState()
            }
        }
    }
}

// Stacked plastic crates: a grid of slots on a moulded body.
func crate(_ name: String, _ body: UInt32) {
    save(name, width: 256, height: 256) { c in
        c.setFillColor(rgb(body).cgColor); c.fill(CGRect(x: 0, y: 0, width: 256, height: 256))
        c.setFillColor(NSColor(white: 0, alpha: 0.55).cgColor)
        for row in 0..<4 { for col in 0..<6 {
            c.fill(CGRect(x: 14 + CGFloat(col) * 40, y: 30 + CGFloat(row) * 50, width: 28, height: 34))
        } }
        c.setFillColor(NSColor(white: 1, alpha: 0.15).cgColor)
        c.fill(CGRect(x: 0, y: 236, width: 256, height: 20))
    }
}
crate("crate_blue", 0x1f5fbf)
crate("crate_red", 0xc8202a)

// ------------------------------------------------------------------ the puller's face
// The rider model's face texture, made younger and Bangladeshi: the white eyebrows and
// moustache become black, and the skin is tanned to a warm brown.
do {
    let glb = try Data(contentsOf: URL(fileURLWithPath: "Assets/Models/pedestrians/old_man/model.glb"))
    let jsonLength = Int(glb.subdata(in: 12..<16).withUnsafeBytes { $0.load(as: UInt32.self) })
    let json = try JSONSerialization.jsonObject(with: glb.subdata(in: 20..<(20 + jsonLength))) as! [String: Any]
    let binStart = 20 + jsonLength + 8
    let images = json["images"] as! [[String: Any]]
    let views = json["bufferViews"] as! [[String: Any]]
    let view = views[images[0]["bufferView"] as! Int]
    let offset = binStart + ((view["byteOffset"] as? Int) ?? 0)
    let bytes = glb.subdata(in: offset..<(offset + (view["byteLength"] as! Int)))
    let source = NSBitmapImageRep(data: bytes)!
    let w = source.pixelsWide, h = source.pixelsHigh
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: w, pixelsHigh: h, bitsPerSample: 8,
                               samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB,
                               bytesPerRow: 0, bitsPerPixel: 0)!
    let tan: (CGFloat, CGFloat, CGFloat) = (0.62, 0.42, 0.3)
    for y in 0..<h {
        for x in 0..<w {
            let p = source.colorAt(x: x, y: y)!.usingColorSpace(.deviceRGB)!
            var (red, green, blue) = (p.redComponent, p.greenComponent, p.blueComponent)
            let maxC = max(red, green, blue), minC = min(red, green, blue)
            if maxC > 0.78 && maxC - minC < 0.1 {
                // grey-white hair: brows and moustache
                (red, green, blue) = (0.06, 0.05, 0.045)
            } else if red > green && red - blue > 0.08 && green > 0.4 {
                // skin (not the dark-red mouth interior): shift towards a warm brown, keeping shading
                let lum = 0.3 * red + 0.59 * green + 0.11 * blue
                let k = lum / 0.68
                (red, green, blue) = (tan.0 * k, tan.1 * k, tan.2 * k)
            }
            // a short black beard and moustache: an ellipse round the jaw and chin, cut off at
            // the cheekbones and leaving the lips clear
            let bx = (CGFloat(x) - 512) / 300, by = (CGFloat(y) - 520) / 175
            let lx = (CGFloat(x) - 512) / 95, ly = (CGFloat(y) - 526) / 20
            let beard = bx * bx + by * by
            // the top edge rises from just under the nose to the sideburns
            let cap = min(640, 572 + 0.26 * abs(CGFloat(x) - 512))
            if beard < 1 && CGFloat(y) < cap && lx * lx + ly * ly > 1 {
                let edge = min(1, (1 - beard) * 6) * min(1, (cap - CGFloat(y)) / 22)
                let hair = 0.62 + CGFloat(Double.random(in: 0..<0.3, using: &random))
                let k = edge * hair
                (red, green, blue) = (red * (1 - k) + 0.05 * k, green * (1 - k) + 0.04 * k, blue * (1 - k) + 0.035 * k)
            }
            rep.setColor(NSColor(deviceRed: min(red, 1), green: min(green, 1), blue: min(blue, 1), alpha: 1), atX: x, y: y)
        }
    }
    try rep.representation(using: .png, properties: [:])!.write(to: out.appendingPathComponent("rider_face.png"))
    print("wrote rider_face.png")
} catch {
    print("rider face skipped: \(error)")
}
