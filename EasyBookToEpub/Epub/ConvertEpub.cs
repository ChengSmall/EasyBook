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
        /// <param name="zip">用于承载EPUB2.0结构的zip打包器</param>
        /// <param name="outputLog">输出日志，null表示不输出</param>
        /// <exception cref="ArgumentNullException">参数是null</exception>
        /// <exception cref="ObjectDisposedException">ebk已释放</exception>
        public static void CreateEpubByEbk(EasyBook ebk, ZipPackagingOperation zip, TextWriter outputLog)
        {
            var builder = new EpubPackageBuilder(ebk, zip, outputLog);
            builder.Run();
        }

        #endregion

    }

}
