// Kareleri ve sesi tek MP4 dosyasında birleştirir.  swift video.swift <kare klasörü> <çıktı.mp4> [Mbit]
import AVFoundation
import AppKit
let k = URL(fileURLWithPath: CommandLine.arguments[1]), cikti = URL(fileURLWithPath: CommandLine.arguments[2])
let kareler = try FileManager.default.contentsOfDirectory(at: k, includingPropertiesForKeys: nil).filter { $0.pathExtension == "jpg" }.sorted { $0.path < $1.path }
let ilk = NSBitmapImageRep(data: try Data(contentsOf: kareler[0]))!, w = ilk.pixelsWide, h = ilk.pixelsHigh
let gecici = k.appendingPathComponent("sessiz.mp4"); try? FileManager.default.removeItem(at: gecici); try? FileManager.default.removeItem(at: cikti)
let y = try AVAssetWriter(outputURL: gecici, fileType: .mp4)
let g = AVAssetWriterInput(mediaType: .video, outputSettings: [AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: w, AVVideoHeightKey: h, AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: CommandLine.arguments.count > 3 ? Int(CommandLine.arguments[3])! * 1_000_000 : 11_000_000]])
let a = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: g, sourcePixelBufferAttributes: [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32ARGB, kCVPixelBufferWidthKey as String: w, kCVPixelBufferHeightKey as String: h])
y.add(g); y.startWriting(); y.startSession(atSourceTime: .zero)
for (i, u) in kareler.enumerated() { autoreleasepool {
    while !g.isReadyForMoreMediaData { usleep(2000) }
    var pb: CVPixelBuffer?; CVPixelBufferPoolCreatePixelBuffer(nil, a.pixelBufferPool!, &pb); CVPixelBufferLockBaseAddress(pb!, [])
    let c = CGContext(data: CVPixelBufferGetBaseAddress(pb!), width: w, height: h, bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(pb!), space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipFirst.rawValue)!
    let s = CGImageSourceCreateWithURL(u as CFURL, nil)!; c.draw(CGImageSourceCreateImageAtIndex(s, 0, nil)!, in: CGRect(x: 0, y: 0, width: w, height: h)); CVPixelBufferUnlockBaseAddress(pb!, [])
    a.append(pb!, withPresentationTime: CMTime(value: Int64(i), timescale: 30)) } }
g.markAsFinished(); let bekle = DispatchSemaphore(value: 0); y.finishWriting { bekle.signal() }; bekle.wait()
let m = AVMutableComposition(), v = AVURLAsset(url: gecici), s = AVURLAsset(url: k.appendingPathComponent("ses.wav"))
let vt = try await v.loadTracks(withMediaType: .video)[0], sure = try await v.load(.duration)
try m.addMutableTrack(withMediaType: .video, preferredTrackID: 1)!.insertTimeRange(CMTimeRange(start: .zero, duration: sure), of: vt, at: .zero)
if let st = try? await s.loadTracks(withMediaType: .audio).first { try m.addMutableTrack(withMediaType: .audio, preferredTrackID: 2)!.insertTimeRange(CMTimeRange(start: .zero, duration: min(sure, try await s.load(.duration))), of: st, at: .zero) }
let e = AVAssetExportSession(asset: m, presetName: AVAssetExportPresetHighestQuality)!
try await e.export(to: cikti, as: .mp4); print("VIDEO", kareler.count, "kare", sure.seconds, "sn")
