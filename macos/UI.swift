import SwiftUI
import WebKit

@main
struct ShiluApp: App {
    @StateObject private var store = Store()
    init() {
        if CommandLine.arguments.contains("--self-test") {
            precondition(shareLinks("示例 https://v.douyin.com/demo/ 测试 https://b23.tv/demo").count == 2)
            precondition(shareLinks("https://bilibili.com.example.com/").isEmpty)
            precondition(Bundle.main.url(forResource:"engine",withExtension:"py") != nil)
            print("Shilu smoke test passed")
            exit(0)
        }
    }
    var body: some Scene {
        Window("拾录",id:"main") {
            Root().environmentObject(store).frame(minWidth:940,minHeight:640)
                .onAppear { store.load() }
        }
        .defaultSize(width:1080,height:740)
        .commands { CommandGroup(replacing:.newItem) {} }
    }
}

struct Root: View {
    @EnvironmentObject var m:Store
    var body: some View {
        NavigationSplitView {
            VStack(alignment:.leading,spacing:12) {
                HStack {
                    Image(nsImage:NSApp.applicationIconImage).resizable().frame(width:46,height:46)
                    VStack(alignment:.leading) {
                        Text("拾录").font(.title2.bold())
                        Text("SHILU  /  1.0.1").font(.caption2).foregroundStyle(.secondary)
                    }
                }.padding(.horizontal,14).padding(.top,16)
                List(Pane.allCases,selection:$m.pane) { pane in
                    Label(pane.rawValue,systemImage:pane.icon).tag(pane).padding(.vertical,6)
                }
                Label(m.installed ? "处理组件已就绪" : "需要安装组件",systemImage:m.installed ? "checkmark.circle" : "arrow.down.circle")
                    .font(.caption).foregroundStyle(.secondary).padding(16)
            }.navigationSplitViewColumnWidth(min:165,ideal:180,max:220)
        } detail: {
            VStack(alignment:.leading,spacing:18) {
                HStack {
                    Text((m.pane ?? .start).rawValue).font(.largeTitle.bold())
                    Spacer()
                    if m.busy { ProgressView().controlSize(.small) }
                    if m.active { Button("停止当前任务") { m.stop() } }
                }
                switch m.pane ?? .start {
                case .start: StartView()
                case .preferences: SettingsView()
                case .author: AuthorView()
                case .revise: ReviseView()
                }
                Spacer(minLength:0)
            }.padding(26).frame(maxWidth:.infinity,maxHeight:.infinity,alignment:.topLeading)
        }.tint(Color(red:0.03,green:0.49,blue:0.46))
        .alert("拾录",isPresented:Binding(get:{ !m.notice.isEmpty },set:{ if !$0 { m.notice = "" } })) {
            Button("好") { m.notice = "" }
        } message: { Text(m.notice) }
    }
}

struct FormatBar: View {
    @EnvironmentObject var m:Store
    var body: some View {
        HStack(spacing:18) {
            Picker("归档到",selection:$m.category) {
                ForEach(["自动分类","知识","游戏","资源","学习","工作","我的技能"],id:\.self) { Text($0) }
            }.frame(width:175)
            Picker("笔记风格",selection:$m.style) {
                ForEach(["速览","详解","实操"],id:\.self) { Text($0) }
            }.pickerStyle(.segmented).frame(width:250)
            if m.pane != .revise { Toggle("保留配图",isOn:$m.shots) }
        }
    }
}

struct StartView: View {
    @EnvironmentObject var m:Store
    var body: some View {
        HStack {
            Text("粘贴 B 站、抖音、小红书的分享内容，可一次添加多个链接。").foregroundStyle(.secondary)
            Spacer()
            Button("清空") { m.input = "" }.disabled(m.input.isEmpty)
            Button("粘贴") { m.input = NSPasteboard.general.string(forType:.string) ?? "" }
        }
        TextEditor(text:$m.input).font(.body).scrollContentBackground(.hidden)
            .padding(10).frame(height:84).background(.background,in:RoundedRectangle(cornerRadius:10))
            .overlay(RoundedRectangle(cornerRadius:10).stroke(Color.secondary.opacity(0.24)))
        FormatBar()
        HStack {
            Button("本地音视频…") { m.choose("local") }
            Button("查看作者") { m.creatorInput = m.input; m.pane = .author; m.lookup() }
                .disabled(m.busy)
            Spacer()
            Button("提取笔记") { m.enqueue(shareLinks(m.input),"video") }
            Button("下载视频") { m.enqueue(shareLinks(m.input),"download") }.buttonStyle(.borderedProminent)
        }.controlSize(.large).disabled(m.configuring)
        Text("提取时，标题和转写文本或原帖正文将发送给 DeepSeek。仅下载视频不使用 API。")
            .font(.callout).foregroundStyle(.secondary)
        Divider()
        HStack {
            Text("任务队列").font(.headline)
            Text("\(m.tasks.filter { !$0.finished }.count) 项待完成").foregroundStyle(.secondary)
            Spacer()
            Button("清除已完成") { m.tasks.removeAll(where:{ $0.finished }) }.disabled(m.busy || m.tasks.isEmpty)
        }
        if m.tasks.isEmpty {
            ContentUnavailableView("暂无任务",systemImage:"tray",description:Text("粘贴后，点击「提取笔记」或「下载视频」开始。"))
        } else {
            ScrollView {
                LazyVStack(spacing:14) {
                    ForEach(m.tasks) { row in
                        HStack(spacing:14) {
                            Image(systemName:row.mode == "download" ? "film" : "doc.text").font(.title2)
                            VStack(alignment:.leading,spacing:5) {
                                Text(row.label).font(.headline).lineLimit(1)
                                Text(row.status).foregroundColor(row.failed ? .red : .secondary).textSelection(.enabled)
                                if !row.finished { ProgressView(value:row.progress) }
                            }
                            Spacer()
                            if let file = row.result {
                                Button("在访达中显示") { NSWorkspace.shared.activateFileViewerSelecting([file]) }
                            } else if row.failed {
                                Button("重试") { m.enqueue([row.source],row.mode) }
                            }
                        }.padding(12).background(.background,in:RoundedRectangle(cornerRadius:10))
                    }
                }
            }
        }
    }
}

struct ReviseView: View {
    @EnvironmentObject var m:Store
    var body: some View {
        Text("选择库中的 Markdown 笔记。拾录会将文字发送给 DeepSeek 重新整理，在新副本中链接原文，保留原文件。")
            .foregroundStyle(.secondary)
        FormatBar()
        Button("选择笔记并整理…") { m.choose("note") }.buttonStyle(.borderedProminent).controlSize(.large).disabled(m.configuring)
    }
}

struct SettingsView: View {
    @EnvironmentObject var m:Store
    var body: some View {
        Form {
            Section("本机处理组件") {
                Text("首次安装需联网下载 Python 和音视频依赖。第一次转写还会下载 Whisper small 模型，请预留足够的磁盘空间。")
                Button(m.installed ? "修复处理组件" : "安装处理组件") { m.install() }
            }
            Section("保存位置") {
                LabeledContent("Obsidian 库") {
                    Text(m.vault.isEmpty ? "未选择" : m.vault).lineLimit(1).truncationMode(.middle)
                    Button("选择…") { m.choose("vault") }
                }
                LabeledContent("视频下载目录") {
                    Text(m.folder.isEmpty ? "未选择" : m.folder).lineLimit(1).truncationMode(.middle)
                    Button("选择…") { m.choose("folder") }
                }
            }
            Section("DeepSeek") {
                SecureField(m.hasKey ? "已保存到钥匙串，输入新密钥可替换" : "API Key",text:$m.keyInput)
                HStack {
                    Button("验证并保存") { m.save() }.disabled(!m.installed || m.keyInput.isEmpty)
                    if m.hasKey {
                        Button("移除密钥",role:.destructive) {
                            if Secret.clear() { m.hasKey = false; m.message = "钥匙串中的密钥已移除。" }
                            else { m.notice = "移除失败，请检查钥匙串权限。" }
                        }
                    }
                }
                Text("提取笔记使用在线 API，按你的账户套餐计费。音视频转写在本机完成。").foregroundStyle(.secondary)
            }
        }.formStyle(.grouped).disabled(m.busy)
        HStack {
            Text(m.message).foregroundStyle(.secondary)
            Spacer()
            Button("返回提取") { m.pane = .start }.disabled(m.configuring)
        }
    }
}

struct Site: NSViewRepresentable {
    let web:WKWebView
    func makeNSView(context:Context) -> WKWebView { web }
    func updateNSView(_ view:WKWebView,context:Context) {}
}

struct AuthorView: View {
    @EnvironmentObject var m:Store
    @State private var web = WKWebView()
    @State private var search = ""
    var shown:[Post] { m.posts.filter { search.isEmpty || $0.title.localizedCaseInsensitiveContains(search) } }
    var picked:[String] { m.posts.filter { m.selection.contains($0.id) }.map(\.link) }
    var body: some View {
        HStack {
            TextField("粘贴作品或作者主页链接",text:$m.creatorInput).textFieldStyle(.roundedBorder)
            Button("读取作者") { m.lookup() }.disabled(m.busy)
        }
        if let url = m.profile {
            HStack {
                Text(m.author).font(.headline).lineLimit(1)
                Spacer()
                Button("返回主页") { web.load(URLRequest(url:url)) }
                Button("添加本页作品") { collect(url) }
            }
            Text("在左侧官方页面滚动或翻页后，点击「添加本页作品」累积清单。仅显示平台允许访问的部分，部分作品可能需要登录。")
                .font(.callout).foregroundStyle(.secondary)
            HSplitView {
                Site(web:web).frame(minWidth:340).onAppear { web.load(URLRequest(url:url)) }
                    .onChange(of:url) { _,new in web.load(URLRequest(url:new)) }
                VStack {
                    TextField("筛选作品",text:$search).textFieldStyle(.roundedBorder)
                    HStack {
                        Button("全选当前") { m.selection.formUnion(shown.map(\.id)) }
                        Button("清空") { m.selection.removeAll() }
                        Spacer()
                        Text("\(m.selection.count) / \(m.posts.count)")
                    }
                    List(shown) { item in
                        Toggle(item.title,isOn:Binding(get:{ m.selection.contains(item.id) },set:{ checked in
                            if checked { m.selection.insert(item.id) } else { m.selection.remove(item.id) }
                        })).toggleStyle(.checkbox).lineLimit(2)
                    }
                }.frame(minWidth:235).padding(.leading,10)
            }
            FormatBar()
            HStack {
                Spacer()
                Button("提取所选笔记") { m.enqueue(picked,"video") }
                Button("下载所选视频") { m.enqueue(picked,"download") }.buttonStyle(.borderedProminent)
            }.disabled(m.selection.isEmpty || m.configuring)
        } else {
            ContentUnavailableView("选择一位作者",systemImage:"person.crop.square",description:Text("读取作者后，可从公开主页选择多条作品。"))
        }
    }
    func collect(_ url:URL) {
        guard let current = web.url, current.scheme == "https", current.host == url.host,
              current.path == url.path || current.path.hasPrefix(url.path+"/") else {
            m.notice = "请先返回对应的作者主页。"; return
        }
        let script = #"""
        (() => {
          const h = location.hostname;
          const sel = h === "www.douyin.com" ? '[data-e2e="user-post-list"] a[href*="/video/"]' :
            h === "space.bilibili.com" ? '.bili-video-card a[href*="/video/BV"],.video-list a[href*="/video/BV"],.bili-cover-card[href*="/video/BV"]' :
            '#userPostedFeeds section.note-item a.cover[href],.feeds-container section.note-item a.cover[href]';
          const rows = [];
          for (const a of document.querySelectorAll(sel)) {
            const u = new URL(a.href);
            const id = u.pathname.split('/').filter(Boolean).pop();
            if (!id || !/^(BV[a-zA-Z0-9]{10}|[0-9]{10,24}|[a-fA-F0-9]{24})$/.test(id)) continue;
            if (u.protocol !== 'https:' || ![h,'www.bilibili.com'].includes(u.hostname)) continue;
            const text = a.title || a.querySelector('img')?.alt || a.closest('section,li,.bili-video-card')?.innerText || a.innerText || id;
            rows.push([id,text.slice(0,130),u.href]);
          }
          return rows;
        })()
        """#
        web.evaluateJavaScript(script) { value,_ in
            guard m.profile == url else { return }
            let before = m.posts.count
            for row in value as? [[String]] ?? [] where row.count == 3 {
                m.append(Post(id:row[0],title:row[1],link:row[2]))
            }
            if m.posts.count == before { m.notice = "本页暂未发现新作品。请等待加载、翻页或直接粘贴作品链接。" }
        }
    }
}
