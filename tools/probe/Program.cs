using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using GreenChrome.Core;

namespace GreenChrome.Tools
{
    /// <summary>
    /// 诊断工具。
    ///
    /// 用法：
    ///   probe.exe [绿色版目录]              列出该目录下的 chrome 进程归属判定
    ///   probe.exe --icon "M3,13h8V3..."     把一段 WPF Geometry 渲染成 ASCII 看形状
    /// </summary>
    class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            if (args.Length > 0 && args[0].IndexOf("--icon", StringComparison.OrdinalIgnoreCase) == 0)
            {
                for (int i = 1; i < args.Length; i++)
                {
                    Console.WriteLine();
                    RenderAscii(args[i]);
                }
                return 0;
            }

            var root = args.Length > 0 ? args[0] : @"D:\GreenSoft\MyChrome";
            var rootNorm = ProcessUtil.NormalizeRoot(root);
            Console.WriteLine("绿色版目录: " + root);
            Console.WriteLine("规范化后 : " + rootNorm);
            Console.WriteLine();

            var groups = ProcessUtil.RunningChromeIn(root);
            if (groups.Count == 0)
            {
                Console.WriteLine("  （没有属于该目录的进程）");
            }
            else
            {
                foreach (var g in groups)
                    Console.WriteLine("  " + g.Path + "   " + g.Count + " 个进程");
            }
            return 0;
        }

        /// <summary>
        /// 点是否在路径内（奇偶规则）。Geometry 本身没有 Contains 方法，
        /// 这里把路径展平成多边形后用射线法判断，足够用来预览图标形状。
        /// </summary>
        static bool Contains(Geometry geometry, System.Windows.Point p)
        {
            var flat = geometry.GetFlattenedPathGeometry();
            bool inside = false;
            foreach (var figure in flat.Figures)
            {
                // net481 的 PathFigure 没有 Points，要从 Segments 里的 PolyLineSegment 取
                foreach (var segment in figure.Segments)
                {
                    var line = segment as System.Windows.Media.PolyLineSegment;
                    if (line == null) continue;
                    var pts = line.Points;
                    if (pts.Count < 2) continue;
                    for (int i = 0; i < pts.Count; i++)
                    {
                        var a = pts[i];
                        var b = pts[(i + 1) % pts.Count];
                        if ((a.Y > p.Y) != (b.Y > p.Y))
                        {
                            double xInt = (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X;
                            if (p.X < xInt) inside = !inside;
                        }
                    }
                }
            }
            return inside;
        }

        /// <summary>把 Geometry 路径渲染成 ASCII，用来肉眼确认图标形状对不对。</summary>
        static void RenderAscii(string pathData)
        {
            const int S = 40;      // 用较大的画布，放大细节
            Geometry geometry;
            try
            {
                geometry = Geometry.Parse(pathData);
            }
            catch (Exception ex)
            {
                Console.WriteLine("解析失败: " + ex.Message);
                return;
            }
            Console.WriteLine("包围盒 = " + geometry.Bounds);

            // 采样点：落在图形内部即算实心
            var b = geometry.Bounds;
            var chars = new char[S, S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    double px = b.Left + b.Width * (x + 0.5) / S;
                    double py = b.Top + b.Height * (y + 0.5) / S;
                    chars[y, x] = Contains(geometry, new System.Windows.Point(px, py)) ? '#' : ' ';
                }
            }
            for (int y = 0; y < S; y++)
            {
                var sb = new System.Text.StringBuilder();
                for (int x = 0; x < S; x++) sb.Append(chars[y, x]);
                Console.WriteLine("|" + sb.ToString().TrimEnd() + "|");
            }
        }
    }
}
