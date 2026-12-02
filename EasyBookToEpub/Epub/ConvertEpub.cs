using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

using Cheng.Algorithm.Compressions;
using Cheng.Algorithm.Compressions.ZipPackagings;
using Cheng.Algorithm.Randoms;
using Cheng.Algorithm.Trees;
using Cheng.DataStructure;
using Cheng.DataStructure.Collections;
using Cheng.DataStructure.Uuids;

namespace Cheng.EasyBooks.ToEpubs
{

    /// <summary>
    /// 将easybook转换为epub2.0的封装
    /// </summary>
    /// <exception cref="Exception">任何方法都有可能引发任何异常，请确保参数正确</exception>
    public static class ConvertEpub
    {

        #region 常量

        /// <summary>
        /// 路径分隔符
        /// </summary>
        public const char pathSeparator = '/';

        private const string cpMimeType = "application/epub+zip";

        private const string cpContainerPath = "META-INF/container.xml";

        private const string cpOpfPath = "OEBPS/content.opf";

        private const string cpNcxPath = "OEBPS/toc.ncx";

        private const string cpXhtmlExt = ".xhtml";

        private const string cpOpfNamespace = "http://www.idpf.org/2007/opf";

        private const string cpDcNamespace = "http://purl.org/dc/elements/1.1/";

        private const string cpNcxNamespace = "http://www.daisy.org/z3986/2005/ncx/";

        private const string cpXhtmlNamespace = "http://www.w3.org/1999/xhtml";

        #endregion

        #region 功能

        /// <summary>
        /// 从ebk创建EPUB2.0结构并添加到zip打包器
        /// </summary>
        /// <param name="ebk">easybook书籍</param>
        /// <param name="zip">用于承载epub2.0结构的zip打包器</param>
        /// <param name="outputLog">输出日志，null表示不输出</param>
        /// <exception cref="ArgumentNullException">参数是null</exception>
        /// <exception cref="ObjectDisposedException">ebk已释放</exception>
        public static void CreateEpubByEbk(EasyBook ebk, ZipPackagingOperation zip, TextWriter outputLog)
        {
            if (ebk is null || zip is null) throw new ArgumentNullException();
            if (!ebk.IsNotDispose) throw new ObjectDisposedException(nameof(ebk));

            var builder = new EpubPackageBuilder(ebk, zip, outputLog);
            builder.Run();
        }

        #endregion

        #region 封装

#if DEBUG
        /// <summary>
        /// 转义xml文本内容
        /// </summary>
#endif
        private static string f_escapeText(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

#if DEBUG
        /// <summary>
        /// 转义xml属性内容
        /// </summary>
#endif
        private static string f_escapeAttr(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

#if DEBUG
        /// <summary>
        /// 将路径分隔符统一为 '/'
        /// </summary>
#endif
        private static string f_pathRep(string path)
        {
            if (path is null) return null;
            return path.Replace('\\', '/');
        }

#if DEBUG
        /// <summary>
        /// 将路径后缀替换为xhtml后缀
        /// </summary>
#endif
        private static string f_changeXhtml(string path)
        {
            int lastSlash = path.LastIndexOf('/');
            int lastDot = path.LastIndexOf('.');
            if (lastDot > lastSlash) return path.Substring(0, lastDot) + cpXhtmlExt;
            return path + cpXhtmlExt;
        }

#if DEBUG
        /// <summary>
        /// 根据扩展名获取图像媒体类型
        /// </summary>
#endif
        private static string f_imageMediaType(string path)
        {
            string ext = Path.GetExtension(path);
            if (ext is null) throw new ArgumentException(nameof(path));
            switch (ext.ToLowerInvariant())
            {
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".bmp": return "image/bmp";
                case ".gif": return "image/gif";
                default: throw new ArgumentException(nameof(path));
            }
        }

        #endregion

        #region 构建器

#if DEBUG
        /// <summary>
        /// epub2.0结构构建器
        /// </summary>
#endif
        private sealed class EpubPackageBuilder
        {

            #region 结构

#if DEBUG
            /// <summary>
            /// 一个阅读顺序文档
            /// </summary>
#endif
            private struct EpubDoc
            {
                public string id;
                public string href;
                public string title;
            }

#if DEBUG
            /// <summary>
            /// 一个图像资源
            /// </summary>
#endif
            private struct ImageItem
            {
                public string id;
                public string href;
                public string mediaType;
            }

            #endregion

            #region 参数

            private readonly EasyBook p_ebk;
            private readonly ZipPackagingOperation p_zip;
            private readonly TextWriter p_log;
            private readonly bool p_print;

            private string p_uuid;
            private string p_lang;
            private string p_bookTitle;

            private bool p_hasCover;
            private string p_coverImageHref;
            private string p_coverImageMediaType;

            private int p_docId;
            private int p_imgId;
            private int p_navCount;
            private int p_maxDepth;

            private int p_cpCount;
            private int p_volCount;
            private int p_imageCount;

            private readonly List<EpubDoc> p_docs;
            private readonly List<ImageItem> p_images;
            private readonly StringBuilder p_navMap;

            #endregion

            #region 构造

#if DEBUG
            /// <summary>
            /// 初始化构建器
            /// </summary>
#endif
            internal EpubPackageBuilder(EasyBook ebk, ZipPackagingOperation zip, TextWriter outputLog)
            {
                p_ebk = ebk;
                p_zip = zip;
                p_log = outputLog;
                p_print = outputLog != null;
                p_docs = new List<EpubDoc>();
                p_images = new List<ImageItem>();
                p_navMap = new StringBuilder(512);
            }

            #endregion

            #region 主流程

#if DEBUG
            /// <summary>
            /// 执行转换
            /// </summary>
#endif
            public void Run()
            {
                f_initBase();

                if (p_print) p_log.WriteLine("正在创建epub2.0基础结构");
                f_setBaseStructure();

                if (p_print) p_log.WriteLine("准备写入书籍内容");
                f_setCover();
                f_writeVolume(p_ebk.VolumeRoot, true, 1);

                if (p_print) p_log.WriteLine("准备拷贝图像数据");
                f_setImages();

                if (p_print) p_log.WriteLine("正在创建资源清单和目录");
                f_setOpf();
                f_setNcx();

                if (p_print) p_log.WriteLine($"转换成功，共{p_cpCount}章 {p_volCount}卷 {p_imageCount}图");
            }

#if DEBUG
            /// <summary>
            /// 初始化基础参数
            /// </summary>
#endif
            private void f_initBase()
            {
                p_bookTitle = p_ebk.Header.name ?? string.Empty;

                string cultureName = CultureInfo.CurrentCulture.Name;
                p_lang = string.IsNullOrEmpty(cultureName) ? "en" : cultureName;

                byte[] buf = new byte[16];
                var rand = new XorshiftRandom(Environment.TickCount - DateTime.Now.Ticks);
                rand.NextBytes(buf);
                p_uuid = "urn:uuid:" + Uuid.CreateFromBytes(buf).SetToUUIDv4().ToString(false);

                p_docId = 0;
                p_imgId = 0;
                p_navCount = 1;
                p_maxDepth = 0;
                p_cpCount = 0;
                p_volCount = 0;
                p_imageCount = 0;
            }

            #endregion

            #region 基础结构

#if DEBUG
            /// <summary>
            /// 写入mimetype和container.xml
            /// </summary>
#endif
            private void f_setBaseStructure()
            {
                // mimetype必须是首项且不压缩
                p_zip.SetDataItem(new GettingMemoryStream(Encoding.ASCII.GetBytes(cpMimeType)), "mimetype", ZipItemPackType.Stored);

                var sb = new StringBuilder(256);
                sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
                sb.Append("<container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\">\n");
                sb.Append("  <rootfiles>\n");
                sb.Append("    <rootfile full-path=\"").Append(cpOpfPath).Append("\" media-type=\"application/oebps-package+xml\"/>\n");
                sb.Append("  </rootfiles>\n");
                sb.Append("</container>\n");
                f_setText(sb.ToString(), cpContainerPath);
            }

#if DEBUG
            /// <summary>
            /// 以utf-8文本写入一个zip项
            /// </summary>
#endif
            private void f_setText(string text, string path)
            {
                p_zip.SetDataItem(new GettingMemoryStream(Encoding.UTF8.GetBytes(text)), path, ZipItemPackType.Deflate);
            }

            #endregion

            #region 封面

#if DEBUG
            /// <summary>
            /// 写入封面页和封面导航点
            /// </summary>
#endif
            private void f_setCover()
            {
                string cover = p_ebk.Header.coverImage;
                if (string.IsNullOrEmpty(cover))
                {
                    p_hasCover = false;
                    return;
                }

                p_hasCover = true;
                p_coverImageHref = f_pathRep(cover);
                p_coverImageMediaType = f_imageMediaType(p_coverImageHref);

                f_writeCoverPage();

                p_docs.Add(new EpubDoc { id = "cover", href = "cover" + cpXhtmlExt, title = p_bookTitle });

                f_appendNavOpen("cover", p_bookTitle, 1);
                f_appendNavContent("cover" + cpXhtmlExt);
                p_navMap.Append("</navPoint>\n");

                f_copyImage(cover, p_coverImageHref);

                if (p_print) p_log.WriteLine("拷贝图像:\"" + p_coverImageHref + "\"");
                p_imageCount++;
            }

#if DEBUG
            /// <summary>
            /// 写入封面显示页
            /// </summary>
#endif
            private void f_writeCoverPage()
            {
                var header = p_ebk.Header;
                var sb = f_newXhtml(p_bookTitle);

                sb.Append("<div><img src=\"").Append(f_escapeAttr(f_imageSrc("cover" + cpXhtmlExt, p_coverImageHref))).Append("\" alt=\"coverImage\"/></div>\n");

                if (!string.IsNullOrEmpty(header.synopsis))
                {
                    sb.Append("<p>synopsis:</p>\n");
                    f_appendLines(sb, header.synopsis);
                }
                if (!string.IsNullOrEmpty(header.publisher))
                {
                    sb.Append("<p>").Append(f_escapeText("© " + header.publisher)).Append("</p>\n");
                }
                if (!string.IsNullOrEmpty(header.author))
                {
                    sb.Append("<p>").Append(f_escapeText("--- " + header.author)).Append("</p>\n");
                }

                f_finishXhtml(sb, "OEBPS/cover" + cpXhtmlExt);
            }

            #endregion

            #region 分卷与章节

#if DEBUG
            /// <summary>
            /// 深度遍历分卷树并写入分卷页和章节页
            /// </summary>
#endif
            private void f_writeVolume(TreeNode<Volume> node, bool isRoot, int depth)
            {
                var vol = node.Value;
                if (vol.volumeType == VolumeType.Empty) return;

                if (vol.volumeType == VolumeType.Node)
                {
                    if (isRoot)
                    {
                        int c = node.Count;
                        for (int i = 0; i < c; i++) f_writeVolume(node[i], false, 1);
                        return;
                    }

                    string href = f_volumePath(node) + cpXhtmlExt;
                    string id = f_nextDocId();
                    string title = vol.name ?? string.Empty;

                    f_writeVolumePage(vol, href, title);
                    f_addDoc(id, href, title);

                    if (p_print) p_log.WriteLine("创建分卷:" + title);
                    p_volCount++;

                    f_appendNavOpen(id, title, depth);
                    f_appendNavContent(href);

                    int c2 = node.Count;
                    for (int i = 0; i < c2; i++) f_writeVolume(node[i], false, depth + 1);

                    p_navMap.Append("</navPoint>\n");
                }
                else if (vol.volumeType == VolumeType.Chapters)
                {
                    string href = f_volumePath(node) + cpXhtmlExt;
                    string id = f_nextDocId();
                    string title = vol.name ?? string.Empty;

                    f_writeVolumePage(vol, href, title);
                    f_addDoc(id, href, title);

                    if (p_print) p_log.WriteLine("创建分卷:" + title);
                    p_volCount++;

                    f_appendNavOpen(id, title, depth);
                    f_appendNavContent(href);

                    var chapters = vol.chapters;
                    if (chapters != null)
                    {
                        for (int i = 0; i < chapters.Count; i++)
                        {
                            var ci = chapters[i];
                            if (ci.chapterFilePath is null) throw new ArgumentNullException();

                            string chref = f_changeXhtml(f_pathRep(ci.chapterFilePath));
                            string chid = f_nextDocId();

                            f_writeChapterPage(ci, chref);
                            f_addDoc(chid, chref, ci.title ?? string.Empty);

                            if (p_print) p_log.WriteLine("创建章节:" + ci.chapterFilePath);
                            p_cpCount++;

                            f_appendNavOpen(chid, ci.title ?? string.Empty, depth + 1);
                            f_appendNavContent(chref);
                            p_navMap.Append("</navPoint>\n");
                        }
                    }

                    p_navMap.Append("</navPoint>\n");
                }
            }

#if DEBUG
            /// <summary>
            /// 获取分卷在epub内的目录路径
            /// </summary>
#endif
            private string f_volumePath(TreeNode<Volume> node)
            {
                var stack = new Stack<string>();
                var tn = node;
                while (true)
                {
                    var parent = tn.Parent;
                    if (parent is null) break;
                    stack.Push(tn.Value.index ?? string.Empty);
                    tn = parent;
                }

                var sb = new StringBuilder(16);
                sb.Append("text");
                while (stack.Count > 0)
                {
                    sb.Append('/');
                    sb.Append(stack.Pop());
                }
                return sb.ToString();
            }

#if DEBUG
            /// <summary>
            /// 写入一个分卷显示页
            /// </summary>
#endif
            private void f_writeVolumePage(Volume vol, string href, string title)
            {
                var sb = f_newXhtml(title);

                var customs = vol.customItems;
                if (customs != null)
                {
                    for (int i = 0; i < customs.Length; i++)
                    {
                        sb.Append("<p>").Append(f_escapeText(customs[i].Key)).Append(": ").Append(f_escapeText(customs[i].Value)).Append("</p>\n");
                    }
                }

                if (!string.IsNullOrEmpty(vol.synopsis))
                {
                    sb.Append("<p>synopsis:</p>\n");
                    f_appendLines(sb, vol.synopsis);
                }

                f_finishXhtml(sb, "OEBPS/" + href);
            }

#if DEBUG
            /// <summary>
            /// 写入一个章节显示页
            /// </summary>
#endif
            private void f_writeChapterPage(ChapterIndex ci, string href)
            {
                string title = ci.title ?? string.Empty;
                var sb = f_newXhtml(title);

                var chapter = p_ebk.CreateChapter(ci);
                var lines = chapter.ChapterLines;
                for (int i = 0; i < lines.Count; i++)
                {
                    var lv = lines[i];
                    if (lv.type == ChapterLineType.Text)
                    {
                        sb.Append("<p>").Append(f_escapeText(lv.value)).Append("</p>\n");
                    }
                    else if (lv.type == ChapterLineType.Image)
                    {
                        string imgHref = "image/" + f_pathRep(lv.value ?? string.Empty);
                        sb.Append("<div><img src=\"").Append(f_escapeAttr(f_imageSrc(href, imgHref))).Append("\" alt=\"image\"/></div>\n");
                    }
                }

                f_finishXhtml(sb, "OEBPS/" + href);
            }

            #endregion

            #region 图像

#if DEBUG
            /// <summary>
            /// 拷贝图像数据并登记资源清单
            /// </summary>
#endif
            private void f_setImages()
            {
                var tree = new List<string>();
                var imageRoot = p_ebk.ImageRoot;
                if (imageRoot != null)
                {
                    f_collectImageFiles(imageRoot, tree);
                }

                for (int i = 0; i < tree.Count; i++)
                {
                    string src = tree[i];
                    string href = f_pathRep(src);
                    if (href == p_coverImageHref) continue;

                    p_images.Add(new ImageItem { id = f_nextImgId(), href = href, mediaType = f_imageMediaType(href) });

                    f_copyImage(src, href);

                    if (p_print) p_log.WriteLine("拷贝图像:\"" + href + "\"");
                    p_imageCount++;
                }
            }

#if DEBUG
            /// <summary>
            /// 递归收集图像文件节点
            /// </summary>
#endif
            private void f_collectImageFiles(TreeNode<TreeNodeData> node, List<string> list)
            {
                int c = node.Count;
                for (int i = 0; i < c; i++)
                {
                    var child = node[i];
                    var value = child.Value;
                    if (value.isFile && value.dataPath != null)
                    {
                        list.Add(value.dataPath);
                    }
                    if (child.Count != 0)
                    {
                        f_collectImageFiles(child, list);
                    }
                }
            }

#if DEBUG
            /// <summary>
            /// 拷贝单个图像到zip
            /// </summary>
#endif
            private void f_copyImage(string src, string href)
            {
                p_zip.SetDataItem(new CompressionParserOpenStreamByPath(p_ebk.BaseDataPack, src), "OEBPS/" + href, ZipItemPackType.Deflate);
            }

            #endregion

            #region opf与ncx

#if DEBUG
            /// <summary>
            /// 创建content.opf
            /// </summary>
#endif
            private void f_setOpf()
            {
                var sb = new StringBuilder(1024);
                sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
                sb.Append("<package xmlns=\"").Append(cpOpfNamespace).Append("\" version=\"2.0\" unique-identifier=\"bookid\">\n");

                sb.Append("<metadata xmlns:dc=\"").Append(cpDcNamespace).Append("\" xmlns:opf=\"").Append(cpOpfNamespace).Append("\">\n");
                var header = p_ebk.Header;
                sb.Append("<dc:title>").Append(f_escapeText(p_bookTitle)).Append("</dc:title>\n");
                if (!string.IsNullOrEmpty(header.author))
                {
                    sb.Append("<dc:creator>").Append(f_escapeText(header.author)).Append("</dc:creator>\n");
                }
                if (!string.IsNullOrEmpty(header.synopsis))
                {
                    sb.Append("<dc:description>").Append(f_escapeText(header.synopsis)).Append("</dc:description>\n");
                }
                if (!string.IsNullOrEmpty(header.publisher))
                {
                    sb.Append("<dc:publisher>").Append(f_escapeText(header.publisher)).Append("</dc:publisher>\n");
                }
                sb.Append("<dc:date>").Append(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append("</dc:date>\n");
                sb.Append("<dc:identifier id=\"bookid\" opf:scheme=\"UUID\">").Append(p_uuid).Append("</dc:identifier>\n");
                sb.Append("<dc:language>").Append(f_escapeText(p_lang)).Append("</dc:language>\n");
                sb.Append("</metadata>\n");

                sb.Append("<manifest>\n");
                sb.Append("<item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/>\n");
                if (p_hasCover)
                {
                    sb.Append("<item id=\"cover-image\" href=\"").Append(f_escapeAttr(p_coverImageHref)).Append("\" media-type=\"").Append(p_coverImageMediaType).Append("\"/>\n");
                }
                for (int i = 0; i < p_docs.Count; i++)
                {
                    sb.Append("<item id=\"").Append(f_escapeAttr(p_docs[i].id)).Append("\" href=\"").Append(f_escapeAttr(p_docs[i].href)).Append("\" media-type=\"application/xhtml+xml\"/>\n");
                }
                for (int i = 0; i < p_images.Count; i++)
                {
                    var img = p_images[i];
                    sb.Append("<item id=\"").Append(f_escapeAttr(img.id)).Append("\" href=\"").Append(f_escapeAttr(img.href)).Append("\" media-type=\"").Append(img.mediaType).Append("\"/>\n");
                }
                sb.Append("</manifest>\n");

                sb.Append("<spine toc=\"ncx\">\n");
                for (int i = 0; i < p_docs.Count; i++)
                {
                    sb.Append("<itemref idref=\"").Append(f_escapeAttr(p_docs[i].id)).Append("\"/>\n");
                }
                sb.Append("</spine>\n");

                if (p_hasCover)
                {
                    sb.Append("<guide>\n");
                    sb.Append("<reference type=\"cover\" title=\"Cover\" href=\"cover").Append(cpXhtmlExt).Append("\"/>\n");
                    sb.Append("</guide>\n");
                }

                sb.Append("</package>\n");

                f_setText(sb.ToString(), cpOpfPath);
            }

#if DEBUG
            /// <summary>
            /// 创建toc.ncx
            /// </summary>
#endif
            private void f_setNcx()
            {
                var sb = new StringBuilder(1024);
                sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
                sb.Append("<!DOCTYPE ncx PUBLIC \"-//NISO//DTD ncx 2005-1//EN\" \"http://www.daisy.org/z3986/2005/ncx-2005-1.dtd\">\n");
                sb.Append("<ncx xmlns=\"").Append(cpNcxNamespace).Append("\" version=\"2005-1\" xml:lang=\"").Append(f_escapeAttr(p_lang)).Append("\">\n");

                sb.Append("<head>\n");
                sb.Append("<meta name=\"dtb:uid\" content=\"").Append(f_escapeAttr(p_uuid)).Append("\"/>\n");
                sb.Append("<meta name=\"dtb:depth\" content=\"").Append(p_maxDepth).Append("\"/>\n");
                sb.Append("<meta name=\"dtb:totalPageCount\" content=\"0\"/>\n");
                sb.Append("<meta name=\"dtb:maxPageNumber\" content=\"0\"/>\n");
                sb.Append("</head>\n");

                sb.Append("<docTitle><text>").Append(f_escapeText(p_bookTitle)).Append("</text></docTitle>\n");

                sb.Append("<navMap>\n");
                sb.Append(p_navMap.ToString());
                sb.Append("</navMap>\n");

                sb.Append("</ncx>\n");

                f_setText(sb.ToString(), cpNcxPath);
            }

            #endregion

            #region xhtml与导航封装

#if DEBUG
            /// <summary>
            /// 创建一个空的xhtml1.1结构
            /// </summary>
#endif
            private StringBuilder f_newXhtml(string title)
            {
                var sb = new StringBuilder(512);
                sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
                sb.Append("<!DOCTYPE html PUBLIC \"-//W3C//DTD XHTML 1.1//EN\" \"http://www.w3.org/TR/xhtml11/DTD/xhtml11.dtd\">\n");
                sb.Append("<html xmlns=\"").Append(cpXhtmlNamespace).Append("\" xml:lang=\"").Append(f_escapeAttr(p_lang)).Append("\">\n");
                sb.Append("<head>\n<title>").Append(f_escapeText(title)).Append("</title>\n</head>\n");
                sb.Append("<body>\n");
                sb.Append("<h1>").Append(f_escapeText(title)).Append("</h1>\n");
                return sb;
            }

#if DEBUG
            /// <summary>
            /// 结束一个xhtml结构并写入zip
            /// </summary>
#endif
            private void f_finishXhtml(StringBuilder sb, string zipPath)
            {
                sb.Append("</body>\n</html>\n");
                f_setText(sb.ToString(), zipPath);
            }

#if DEBUG
            /// <summary>
            /// 逐行写入文本段落
            /// </summary>
#endif
            private void f_appendLines(StringBuilder sb, string text)
            {
                using (var reader = new StringReader(text))
                {
                    while (true)
                    {
                        var line = reader.ReadLine();
                        if (line is null) break;
                        sb.Append("<p>").Append(f_escapeText(line)).Append("</p>\n");
                    }
                }
            }

#if DEBUG
            /// <summary>
            /// 计算文档到图像资源的相对路径
            /// </summary>
#endif
            private string f_imageSrc(string docHref, string imageHref)
            {
                int slashCount = 0;
                int len = docHref.Length;
                for (int i = 0; i < len; i++)
                {
                    if (docHref[i] == '/') slashCount++;
                }

                var sb = new StringBuilder(slashCount * 3 + imageHref.Length);
                for (int i = 0; i < slashCount; i++) sb.Append("../");
                sb.Append(imageHref);
                return sb.ToString();
            }

#if DEBUG
            /// <summary>
            /// 生成下一个文档id
            /// </summary>
#endif
            private string f_nextDocId()
            {
                return "doc-" + p_docId++;
            }

#if DEBUG
            /// <summary>
            /// 生成下一个图像id
            /// </summary>
#endif
            private string f_nextImgId()
            {
                return "img-" + p_imgId++;
            }

#if DEBUG
            /// <summary>
            /// 添加一个阅读顺序文档
            /// </summary>
#endif
            private void f_addDoc(string id, string href, string title)
            {
                p_docs.Add(new EpubDoc { id = id, href = href, title = title });
            }

#if DEBUG
            /// <summary>
            /// 开始一个导航点
            /// </summary>
#endif
            private void f_appendNavOpen(string id, string title, int depth)
            {
                p_navMap.Append("<navPoint id=\"").Append(f_escapeAttr(id)).Append("\" playOrder=\"").Append(p_navCount).Append("\">\n");
                p_navCount++;
                if (depth > p_maxDepth) p_maxDepth = depth;
                p_navMap.Append("<navLabel><text>").Append(f_escapeText(title)).Append("</text></navLabel>\n");
            }

#if DEBUG
            /// <summary>
            /// 添加导航点内容引用
            /// </summary>
#endif
            private void f_appendNavContent(string href)
            {
                p_navMap.Append("<content src=\"").Append(f_escapeAttr(href)).Append("\"/>\n");
            }

            #endregion

        }

        #endregion

    }

}
