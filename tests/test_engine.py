"""Offline tests using synthetic metadata and a temporary vault."""
from pathlib import Path
import json
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))
import engine as worker


class EngineTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.vault = Path(folder.name).resolve()
        (self.vault / ".obsidian").mkdir()
        self.meta = dict(id="DY1234567890123456789", title="示例 / Demo",
                         author="Author", platform="抖音",
                         url="https://www.douyin.com/video/1234567890123456789")
        self.obj = dict(summary="Example", category="知识",
                        tags=["例子"], points=[dict(second=9, heading="First", body="Detail")])

    def write(self, category="自动分类", origin=None):
        with patch.object(worker, "emit") as emit:
            worker.write(self.vault, self.meta, self.obj, {}, 20,
                         {"category": category, "style": "实操"}, origin, "fixture")
            return Path(emit.call_args.args[1])

    def test_duplicate_and_timestamps(self):
        note = self.write()
        self.assertIn("00:09", note.read_text("utf-8"))
        self.assertEqual(worker.find_duplicate(self.vault, self.meta), note)

    def test_preserves_existing_files_and_indexes(self):
        index = self.vault / "首页.md"
        index.write_text("original", "utf-8")
        first = self.write()
        first.write_text("manual edit", "utf-8")
        second = self.write()
        self.assertNotEqual(first, second)
        self.assertEqual(first.read_text("utf-8"), "manual edit")
        self.assertEqual(index.read_text("utf-8"), "original")

    def test_rewrite_links_to_original(self):
        first = self.write()
        original = first.read_bytes()
        copy = self.write("游戏", first)
        self.assertEqual(copy.parent.name, "游戏")
        self.assertIn(first.stem, copy.read_text("utf-8"))
        self.assertEqual(original, first.read_bytes())

    def test_invalid_category_rejected(self):
        with self.assertRaises(ValueError):
            self.write("../outside")

    def test_bilibili_parts(self):
        video = "BV0000000001"
        path = self.vault / "demo.md"
        path.write_text("https://www.bilibili.com/video/" + video + "/?p=3", "utf-8")
        self.assertIsNone(worker.find_duplicate(self.vault, {"id": video}))
        self.assertEqual(worker.find_duplicate(self.vault, {"id": video + "-P3"}), path)

    def test_xhs_text_post(self):
        code = "a" * 24
        url = "https://www.xiaohongshu.com/explore/" + code
        note = {"noteId": code, "type": "normal", "title": "Photo essay",
                "desc": "A short test post", "user": {"userId": "b"*24, "nickname": "Example"}}
        html = json.dumps({"noteDetailMap": {code: {"note": note}}})
        with patch.object(worker, "page", return_value=(url, html)):
            self.assertTrue(worker.metadata(url)["isText"])
            self.assertEqual(worker.profile(url)["name"], "Example")

    def test_xhs_share_link_video(self):
        code = "c" * 24
        url = "https://www.xiaohongshu.com/discovery/item/" + code
        note = {"noteId": code, "type": "video", "user": {"userId": "d"*24},
                "video": {"media": {"stream": {"h264": [
                    {"masterUrl": "https://example.xhscdn.com/test.mp4", "duration": 32000}
                ]}}}}
        html = json.dumps({"noteData": {"data": {"noteData": note}}})
        with patch.object(worker, "page", return_value=(url, html)):
            meta = worker.metadata("https://xhslink.com/o/example")
            self.assertEqual(meta["sec"], 32)
            self.assertFalse(meta["isText"])

    def test_download_without_key(self):
        with patch.object(worker, "download") as download, patch.object(worker, "deep") as deep:
            worker.main({"mode": "download", "input": "example"})
            download.assert_called_once()
            deep.assert_not_called()

    def test_external_host_not_accepted(self):
        self.assertFalse(worker.allowed("douyin.com.example.org", worker.sites))
        self.assertTrue(worker.allowed("v.douyin.com", worker.sites))


if __name__ == "__main__":
    unittest.main()
