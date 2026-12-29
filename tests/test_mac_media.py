"""Exercise macOS PyAV paths without any network calls or personal files."""
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))
import engine

class FileTest(unittest.TestCase):
    def test_collision(self):
        with tempfile.TemporaryDirectory() as root:
            src, dest = Path(root)/"new", Path(root)/"existing"
            src.write_bytes(b"new")
            dest.write_bytes(b"original")
            with self.assertRaises(FileExistsError):
                engine.publish_file(src, dest)
            self.assertEqual(dest.read_bytes(), b"original")

    @unittest.skipUnless(sys.platform == "darwin", "macOS media pipeline")
    def test_mux_probe_and_still(self):
        import av
        import numpy as np
        from PIL import Image
        with tempfile.TemporaryDirectory() as root:
            video, audio, target, still = [Path(root)/p for p in ("v.mp4","a.m4a","combined.mp4","shot.jpg")]
            with av.open(str(video), "w") as out:
                stream = out.add_stream("mpeg4", rate=10)
                stream.width, stream.height = 160, 120
                frame = av.VideoFrame.from_ndarray(np.zeros((120,160,3), dtype="uint8"), format="rgb24")
                for _ in range(10):
                    out.mux(stream.encode(frame))
                out.mux(stream.encode())
            with av.open(str(audio), "w", format="mp4") as out:
                stream = out.add_stream("aac", rate=48000)
                af = av.AudioFrame.from_ndarray(np.zeros((2,48000),dtype="float32"), format="fltp", layout="stereo")
                af.sample_rate = 48000
                out.mux(stream.encode(af))
                out.mux(stream.encode())
            engine.mac_mux(video,audio,target)
            info = engine.mac_probe(target)
            self.assertEqual({s["codec_type"] for s in info["streams"]}, {"video","audio"})
            self.assertGreater(info["format"]["duration"], 0.8)
            engine.mac_frame(target, 0.2, still)
            with Image.open(still) as im:
                self.assertEqual(im.size, (160,120))
