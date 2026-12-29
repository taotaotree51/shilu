import SwiftUI
import Security
import UniformTypeIdentifiers

enum Pane: String, CaseIterable, Identifiable {
    case start = "提取与下载", author = "作者作品", revise = "重新整理", preferences = "设置"
    var id: Self { self }
    var icon: String {
        switch self {
        case .start: return "tray.and.arrow.down"
        case .author: return "person.crop.square"
        case .revise: return "doc.text"
        case .preferences: return "gearshape"
        }
    }
}

enum Secret {
    static var query: [String:Any] {
        [kSecClass as String:kSecClassGenericPassword,
         kSecAttrService as String:"com.taotaotree51.shilu", kSecAttrAccount as String:"DeepSeek"]
    }
    static func read() -> String? {
        var q = query
        q[kSecReturnData as String] = true
        var result: CFTypeRef?
        guard SecItemCopyMatching(q as CFDictionary, &result) == errSecSuccess,
              let data = result as? Data else { return nil }
        return String(data:data,encoding:.utf8)
    }
    static func save(_ key:String) -> Bool {
        let value = [kSecValueData as String:Data(key.utf8)]
        let status = SecItemUpdate(query as CFDictionary, value as CFDictionary)
        if status == errSecItemNotFound {
            return SecItemAdd(query.merging(value) { _,new in new } as CFDictionary,nil) == errSecSuccess
        }
        return status == errSecSuccess
    }
    static func clear() -> Bool {
        let status = SecItemDelete(query as CFDictionary)
        return status == errSecSuccess || status == errSecItemNotFound
    }
}

func shareLinks(_ text:String) -> [String] {
    let pattern = #"https?://[^\s，。！《》、<>"“”]+"#
    let clean = text.replacingOccurrences(of:"\\:",with:":")
    let regex = try! NSRegularExpression(pattern:pattern,options:.caseInsensitive)
    let hosts = ["douyin.com","iesdouyin.com","bilibili.com","b23.tv","bili2233.cn","xiaohongshu.com","xhslink.com"]
    var seen = Set<String>()
    return regex.matches(in:clean,range:NSRange(clean.startIndex...,in:clean)).compactMap { match in
        guard let range = Range(match.range,in:clean) else { return nil }
        let link = String(clean[range]).trimmingCharacters(in:CharacterSet(charactersIn:")],.;!）"))
        guard let url = URL(string:link), let host = url.host?.lowercased(), url.user == nil,
              hosts.contains(where:{ host == $0 || host.hasSuffix("."+$0) }), seen.insert(link).inserted else { return nil }
        return link
    }
}

struct Post: Identifiable {
    let id, title, link:String
}
struct Row: Identifiable {
    let id = UUID()
    let source, mode, vault, folder, category, style:String
    let shots:Bool
    var label:String
    var status = "等待中"
    var progress = 0.0
    var result:URL?
    var failed = false
    var finished = false
}

@MainActor final class Store: ObservableObject {
    @Published var pane:Pane? = .start
    @Published var input = ""
    @Published var creatorInput = ""
    @Published var keyInput = ""
    @Published var category = "自动分类"
    @Published var style = "详解"
    @Published var shots = true
    @Published var vault = UserDefaults.standard.string(forKey:"vault") ?? ""
    @Published var folder = UserDefaults.standard.string(forKey:"folder") ?? ""
    @Published var hasKey = false
    @Published var installed = false
    @Published var active = false
    @Published var configuring = false
    @Published var message = ""
    @Published var notice = ""
    @Published var author = ""
    @Published var tasks:[Row] = []
    @Published var posts:[Post] = []
    @Published var selection = Set<String>()
    @Published var profile:URL?
    private var process:Process?
    private var cancelled = false
    let home = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support/Shilu")
    var python:URL { home.appendingPathComponent("runtime/bin/python") }
    var marker:URL { home.appendingPathComponent("ready-1.0.1") }
    var resource:URL { Bundle.main.resourceURL! }
    var busy:Bool { active || configuring }

    func load() {
        hasKey = Secret.read() != nil
        installed = FileManager.default.isExecutableFile(atPath:python.path) && FileManager.default.fileExists(atPath:marker.path)
        if !installed || vault.isEmpty { pane = .preferences }
    }
    func choose(_ kind:String) {
        let panel = NSOpenPanel()
        let files = ["local","note"].contains(kind)
        panel.canChooseDirectories = !files
        panel.canChooseFiles = files
        panel.allowsMultipleSelection = files
        panel.canCreateDirectories = kind == "folder"
        if kind == "local" { panel.allowedContentTypes = [.movie,.audio] }
        if kind == "note" {
            if !vault.isEmpty { panel.directoryURL = URL(fileURLWithPath:vault) }
            panel.allowedContentTypes = [UTType(filenameExtension:"md") ?? .plainText]
        }
        guard panel.runModal() == .OK, let url = panel.url else { return }
        if files { enqueue(panel.urls.map(\.path),kind); return }
        if kind == "vault" {
            guard FileManager.default.fileExists(atPath:url.appendingPathComponent(".obsidian").path) else {
                notice = "请选取包含 .obsidian 的库根目录。"; return
            }
            vault = url.path
        } else { folder = url.path }
        UserDefaults.standard.set(url.path,forKey:kind)
    }
    func ready() -> Bool {
        if !installed { pane = .preferences; notice = "请先安装处理组件。"; return false }
        return !configuring
    }
    func enqueue(_ sources:[String], _ mode:String) {
        guard ready() else { return }
        guard !sources.isEmpty else { notice = "请先粘贴有效链接或勾选作品。"; return }
        if mode == "download" {
            if folder.isEmpty { choose("folder"); if folder.isEmpty { return } }
        } else if !hasKey || vault.isEmpty {
            pane = .preferences; notice = "请选择 Obsidian 库并保存 DeepSeek API Key。"; return
        }
        if mode == "note" || sources.count > 1 {
            let alert = NSAlert()
            alert.messageText = "确认处理 \(sources.count) 项内容？"
            alert.informativeText = mode == "download" ? "视频将保存到 \(folder)" :
                "标题与转写文本、图文正文或所选笔记的文字将发给 DeepSeek，可能产生 API 费用。将另存为新笔记。"
            alert.addButton(withTitle:"继续")
            alert.addButton(withTitle:"取消")
            guard alert.runModal() == .alertFirstButtonReturn else { return }
        }
        for source in sources {
            let label = mode == "local" || mode == "note" ? URL(fileURLWithPath:source).lastPathComponent : String(source.prefix(100)).components(separatedBy:"?")[0]
            tasks.append(Row(source:source,mode:mode,vault:vault,folder:folder,category:category,style:style,shots:shots,label:label))
        }
        pane = .start
        pump()
    }
    func stop() {
        cancelled = true
        if let p = process, p.isRunning { p.terminate() }
    }
    func run(_ job:[String:Any]?, line:(String,[String])->Void) async -> Bool {
        let p = Process(), output = Pipe(), input = Pipe()
        p.executableURL = job == nil ? URL(fileURLWithPath:"/bin/bash") : python
        p.arguments = job == nil ? [resource.appendingPathComponent("runtime.sh").path] :
            ["-I","-u",resource.appendingPathComponent("engine.py").path]
        p.standardOutput = output
        p.standardError = FileHandle.nullDevice
        p.standardInput = input
        cancelled = false
        process = p
        defer { process = nil }
        do {
            let data = try job.map { try JSONSerialization.data(withJSONObject:$0) }
            try p.run()
            if let data { try input.fileHandleForWriting.write(contentsOf:data + Data([10])) }
            try input.fileHandleForWriting.close()
            for try await text in output.fileHandleForReading.bytes.lines {
                let parts = text.components(separatedBy:"\t")
                line(parts[0],Array(parts.dropFirst()))
            }
            await Task.detached { p.waitUntilExit() }.value
            return !cancelled && p.terminationStatus == 0
        } catch {
            if p.isRunning { p.terminate() }
            return false
        }
    }
    func pump() {
        guard !busy, let i = tasks.firstIndex(where:{ !$0.finished }) else { return }
        active = true
        Task {
            defer { tasks[i].finished = true; active = false; pump() }
            let row = tasks[i]
            var job:[String:Any] = ["input":row.source,"mode":row.mode,"vault":row.vault,"folder":row.folder,
                                  "category":row.category,"style":row.style,"shots":row.shots]
            if row.mode != "download" {
                guard let key = Secret.read() else {
                    tasks[i].failed = true; tasks[i].status = "未能读取钥匙串，请重新保存密钥。"; return
                }
                job["key"] = key
            }
            tasks[i].status = "正在启动"
            _ = await run(job) { event,args in
                guard let value = args.first else { return }
                switch event {
                case "progress":
                    self.tasks[i].progress = (Double(value) ?? 0)/100
                    self.tasks[i].status = args.last ?? ""
                case "title": self.tasks[i].label = value
                case "done","downloaded","duplicate":
                    self.tasks[i].result = URL(fileURLWithPath:value)
                    self.tasks[i].progress = 1
                    self.tasks[i].status = event == "done" ? "已写入笔记" : event == "duplicate" ? "已有笔记" : args.last ?? "下载完成"
                case "error": self.tasks[i].failed = true; self.tasks[i].status = value
                default: break
                }
            }
            if tasks[i].result == nil && !tasks[i].failed {
                tasks[i].failed = true
                tasks[i].status = cancelled ? "已停止" : "处理组件异常退出，请在设置中修复组件。"
            }
        }
    }
    func install() {
        guard !busy else { return }
        configuring = true
        message = "正在准备安装…"
        Task {
            defer { configuring = false }
            let ok = await run(nil) { _,args in self.message = args.last ?? "正在安装…" }
            if ok {
                do { try Data().write(to:marker); installed = true; message = "处理组件已就绪" }
                catch { message = "无法保存安装状态，请检查目录权限。" }
            } else { message = "安装失败，请检查网络、磁盘空间以及 GitHub 和 PyPI 连接后重试。" }
        }
    }
    func save() {
        let key = keyInput.trimmingCharacters(in:.whitespacesAndNewlines)
        guard !busy, ready(), !key.isEmpty else { return }
        configuring = true
        message = "正在验证密钥…"
        Task {
            defer { configuring = false }
            var valid = false
            let ok = await run(["mode":"test","key":key]) { event,args in
                if event == "valid" { valid = true }
                if event == "error" { self.message = args.first ?? "验证失败" }
            }
            if ok && valid {
                if Secret.save(key) { hasKey = true; keyInput = ""; message = "已验证并保存到 macOS 钥匙串。" }
                else { message = "无法保存到钥匙串。" }
            } else if message == "正在验证密钥…" { message = "验证失败，请检查网络或修复组件。" }
        }
    }
    func append(_ post:Post) {
        guard !post.id.isEmpty, !posts.contains(where:{ $0.id == post.id }), !shareLinks(post.link).isEmpty else { return }
        posts.append(post)
    }
    func lookup() {
        guard !busy, ready() else { return }
        guard let url = shareLinks(creatorInput).first else { notice = "请粘贴作品或作者主页链接。"; return }
        configuring = true
        posts = []; selection = []; profile = nil; author = ""
        Task {
            defer { configuring = false }
            _ = await run(["mode":"profile","input":url]) { event,args in
                guard let value = args.first else { return }
                if event == "error" { self.notice = value; return }
                guard event == "profile", let info = try? JSONSerialization.jsonObject(with:Data(value.utf8)) as? [String:Any],
                      let uid = info["uid"] as? String, uid.range(of:"^[0-9a-zA-Z_-]+$",options:.regularExpression) != nil else { return }
                let platform = info["platform"] as? String
                let prefix = platform == "dy" ? "https://www.douyin.com/user/" : platform == "xhs" ?
                    "https://www.xiaohongshu.com/user/profile/" : "https://space.bilibili.com/"
                self.profile = URL(string:prefix+uid+(platform == "bili" ? "/upload/video" : ""))
                self.author = info["name"] as? String ?? "作者"
                if let id = info["vid"] as? String {
                    self.append(Post(id:id,title:info["title"] as? String ?? id,link:url))
                }
                for item in info["extras"] as? [[String:String]] ?? [] {
                    if let id = item["id"] { self.append(Post(id:id,title:item["title"] ?? id,link:"https://www.bilibili.com/video/"+id)) }
                }
            }
            if profile == nil && notice.isEmpty { notice = "未找到作者，请尝试粘贴主页地址。" }
        }
    }
}
