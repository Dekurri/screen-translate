// 译文的排版：认出模型写的标题、加粗、表格（Markdown 写法），再照样子画到译文框里。
// 用 Windows 自带的 csc 编译，所以只能用 C# 5 的写法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;

/// 一张表：一行行格子，第一行是表头。每行格子一样多
class Sheet {
    public readonly List<string[]> Rows; public readonly int Cols;
    public Sheet(IEnumerable<string[]> rows) {
        var all = rows.ToList(); Cols = all.Max(r => r.Length);
        Rows = all.Select(r => r.Concat(Enumerable.Repeat("", Cols - r.Length)).ToArray()).ToList();
    }
    /// 换掉每格里的字，行列不变
    public Sheet Map(Func<string, string> change) { return new Sheet(Rows.Select(r => r.Select(change).ToArray())); }
    public override string ToString() {
        Func<string[], string> line = r => "| " + string.Join(" | ", r.Select(c => c.Replace("|", "\\|"))) + " |";
        return string.Join("\n", new[] { line(Rows[0]), "|" + string.Concat(Enumerable.Repeat("---|", Cols)) }.Concat(Rows.Skip(1).Select(line)));
    }
}

/// 排好版的一块：一段字，或者一张表
class Block { public string Text = ""; public bool Head; public Sheet Table; public CharacterRange[] Bold = new CharacterRange[0]; }

static class Md {
    static readonly Regex Rule = new Regex(@"^\s*(?=[^|]*\|)\|?\s*(:-+:?|-{2,}:?|-+:)\s*(\|\s*(:-+:?|-{2,}:?|-+:)\s*)*\|?\s*$"), Cell = new Regex(@"(?<!\\)\|"); // Rule：表头下面那行 | :--- | :--- |
    static readonly Regex Strong = new Regex(@"(?<![A-Za-z0-9*])\*\*(?=[^\s*])([^*\n]+?)(?<=[^\s*])\*\*(?![A-Za-z0-9*])");
    static string[] Cells(string line) {
        string s = line.Trim(); if (s.StartsWith("|")) s = s.Substring(1); if (s.EndsWith("|") && !s.EndsWith("\\|")) s = s.Substring(0, s.Length - 1);
        return Cell.Split(s).Select(c => Regex.Replace(c.Replace("\\|", "|"), @"<br\s*/?>", " ").Trim()).ToArray();
    }

    static bool Any(string t) { return t.IndexOf('|') >= 0 || t.IndexOf('\t') >= 0; }
    /// 从上往下读：普通的行照给，写成 | 甲 | 乙 | 的几行并成一张表。带竖线的普通句子、数学里的 |x| 不算表
    public static List<object> Read(string t) {
        var line = t.Replace("\r", "").Split('\n'); var o = new List<object>();
        for (int i = 0; i < line.Length; ) {
            int end = i; while (end < line.Length && Cell.IsMatch(line[end])) end++; // 连着的、带竖线的几行
            if (end == i) { // 模型有时用制表符隔开格子：连着几行、个数一样，也是表
                int tabs = line[i].Trim().Count(c => c == '\t'); while (tabs > 0 && end < line.Length && line[end].Trim().Count(c => c == '\t') == tabs) end++;
                if (end - i < 2) { o.Add(line[i++]); continue; }
                o.Add(new Sheet(line.Skip(i).Take(end - i).Select(r => r.Trim().Split('\t').Select(c => c.Trim()).ToArray()))); i = end; continue;
            }
            var block = line.Skip(i).Take(end - i).ToArray(); int rule = Array.FindIndex(block, b => Rule.IsMatch(b));
            bool boxed = block.Length > 1 && block.All(b => Regex.IsMatch(b, @"^\s*\|.*\|\s*$")) && block.Select(b => Cells(b).Length).Distinct().Count() == 1 && Cells(block[0]).Length > 1;
            var rows = block.Where(b => !Rule.IsMatch(b)).Select(Cells).ToList();
            if (rule < 0 && !boxed || rows.Count == 0) o.AddRange(block);
            else {
                int more = rule == 1 && !block[0].TrimStart().StartsWith("|") ? rows[0].Length - Cells(block[1]).Length : 0; // 表格标题和表头粘在了一行
                if (more > 0) { o.Add(string.Join(" ", rows[0].Take(more))); rows[0] = rows[0].Skip(more).ToArray(); }
                o.Add(new Sheet(rows));
            }
            i = end;
        }
        return o;
    }

    static readonly Dictionary<string, string> Signs = ("cdot · times × div ÷ pm ± leq ≤ le ≤ geq ≥ ge ≥ neq ≠ ne ≠ approx ≈ sim ~ infty ∞ rightarrow → to → leftarrow ← sum ∑ prod ∏ int ∫ sqrt √ partial ∂ in ∈ ldots … dots … cdots … quad \u2003 alpha α beta β gamma γ delta δ epsilon ε varepsilon ε zeta ζ eta η theta θ lambda λ mu μ nu ν pi π rho ρ sigma σ tau τ phi φ varphi φ chi χ psi ψ omega ω Gamma Γ Delta Δ Theta Θ Lambda Λ Pi Π Sigma Σ Phi Φ Psi Ψ Omega Ω "
        + string.Join(" ", "log ln exp sin cos tan max min arg lim softmax".Split(' ').Select(w => w + " " + w))).Split(' ').Select((w, i) => new { w, i }).GroupBy(x => x.i / 2).ToDictionary(g => g.First().w, g => g.Last().w);
    /// 公式的写法换成平常的字：$P_{drop}$ → P_drop，10^{20} → 10²⁰，\cdot → ·。价钱、路径不动
    static string Sums(string t) {
        if (t.IndexOfAny(new[] { '$', '\\', '^', '_' }) < 0) return t;
        t = Regex.Replace(t, @"\$(?=[^\s$])([^$\n\u2e80-\uffff]{1,120}?)(?<=[^\s$])\$(?!\d)", m => Regex.IsMatch(m.Groups[1].Value, @"[\\_^=]|^[A-Za-z](\([^()]*\))?$") ? m.Groups[1].Value : m.Value);
        for (int i = 0; i < 3; i++) t = Regex.Replace(Regex.Replace(Regex.Replace(t, @"\\sqrt\{([^{}]*)\}", "√($1)"), @"\\(?:text|mathrm|mathbf|mathit|operatorname)\{([^{}]*)\}", "$1"), @"\\frac\{([^{}]*)\}\{([^{}]*)\}", "$1/$2"); // 套了几层的，从里往外拆
        t = Regex.Replace(t, @"(?<![A-Za-z0-9:\\/.])\\([A-Za-z]+)(?![A-Za-z\\])|(?<=[A-Za-z0-9)}])\\(cdot|times|leq|geq)(?![A-Za-z])", m => { string to, w = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value; return Signs.TryGetValue(w, out to) ? to : m.Value; });
        t = Regex.Replace(t, @"(?<=[A-Za-z0-9)\]\p{IsGreek}])_\{([^{}\n]{1,20})\}", "_$1");
        return Regex.Replace(t, @"(?<=[A-Za-z0-9)\]])\^(?:\{(-?\d{1,4})\}|(-?\d{1,4})(?![\d.]))", m => string.Concat((m.Groups[1].Value + m.Groups[2].Value).Select(c => c == '-' ? '⁻' : "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0'])));
    }

    /// 模型爱加的记号收拾干净。keep：标题和加粗留着，写法统一成“# 标题”“**加粗**”；不留就只剩字
    static string Marks(string t, bool keep) {
        t = Regex.Replace(t, @"(?<![A-Za-z0-9*])(\*{2,3})(?=[^\s*])([^*]+?)(?<=[^\s*])\1(?![A-Za-z0-9*])", m => keep && m.Groups[2].Value.IndexOf('\n') < 0 ? "\u0001" + m.Groups[2].Value + "\u0002" : m.Groups[2].Value);
        t = Regex.Replace(t, @"(?m)^([ \t]*)\*\*(?=[^\s*])|(?<=[^\s*])\*\*(?=[ \t]*\r?$)", "$1"); // 跨行加粗，只剩一头的
        t = Sums(t); if (keep) t = Regex.Replace(t, @"(?m)^([ \t]*)\*[ \t]+(?=\S)", "$1• ");
        t = Regex.Replace(t, @"(?m)^[ \t]*#{1,6}[ \t]+(?=\S)(.*)$", m => keep ? "# " + m.Groups[1].Value.Replace("\u0001", "").Replace("\u0002", "") : m.Groups[1].Value);
        return t.Replace("\u0001", "**").Replace("\u0002", "**");
    }
    /// 原文里有标题或加粗。没有的话，译文里的就是模型自己加的
    public static bool Marked(string t) { return Regex.IsMatch(t, @"(?m)^# \S") || Strong.IsMatch(t); }
    /// 模型常常不标标题。文章里前后都空行、后面跟着长段落的短行，就当标题。至少有两段长的才算文章，免得动到对话
    public static string Heads(string t) {
        var part = Regex.Split(t, @"\n[ \t]*\n+"); Func<string, bool> big = s => s.Length >= 80 && !Any(s); if (part.Count(big) < 2) return t;
        for (int i = 0; i + 1 < part.Length; i++) if (big(part[i + 1]) && part[i].Length <= 60 && Regex.IsMatch(part[i], @"^[\p{Lu}\d][^\n|]*[\p{L}\d)]$") && !Regex.IsMatch(part[i], @"^\d+[.)] ")) part[i] = "# " + part[i];
        return string.Join("\n\n", part);
    }
    /// 只留字：没有加粗和标题的记号，表格一行就是一行字，格子之间用 gap 隔开。复制、日文韩文的对话用它
    public static string Flat(string t, string gap) {
        t = Marks(t, false); if (!Any(t)) return t.Trim();
        var o = new List<string>(); bool table = false;
        foreach (var x in Read(t)) {
            var s = x as Sheet; if (s == null) { if (table && ((string)x).Trim().Length > 0) o.Add(""); o.Add((string)x); } // 表格和后面的正文隔开
            else o.AddRange(s.Rows.Select(r => string.Join(gap, gap == "\t" ? r : r.Where(c => c.Length > 0).ToArray())).Where(r => r.Trim().Length > 0));
            table = s != null;
        }
        return string.Join("\n", o).Trim();
    }
    /// 留着格式，写法统一好。marks：标题和加粗要不要留；表格总是留着
    public static string Keep(string t, bool marks) {
        t = Marks(t, marks); if (!Any(t)) return t.Trim();
        return string.Join("\n", Read(t).Select(x => x.ToString())).Trim();
    }
    public static string Soft(string cell) { return Strong.Replace(cell, "$1"); }
    public static bool IsBold(string cell) { return cell.Length > 4 && Strong.Replace(cell, "").Length == 0; }

    /// 分成一块一块，好画出来。没有格式的整段就是一块，和原来的画法一样
    public static List<Block> Blocks(string t) {
        var o = new List<Block>(); var text = new List<string>();
        Action close = () => { if (text.Any(s => s.Trim().Length > 0)) o.Add(Bolden(string.Join("\n", text).Trim('\n'))); text.Clear(); };
        foreach (var x in Read(t)) {
            var s = x as Sheet; string line = x as string;
            if (s != null) { close(); o.Add(new Block { Table = s }); }
            else if (Regex.IsMatch(line, @"^# \S")) { close(); o.Add(new Block { Text = line.Substring(2), Head = true }); }
            else text.Add(line);
        }
        if (o.Count == 0) return new List<Block> { Bolden(t) }; // 全是普通的字，一个字都不动
        close(); return o;
    }
    static Block Bolden(string t) {
        var bold = new List<CharacterRange>(); int cut = 0;
        string s = Strong.Replace(t, m => { bold.Add(new CharacterRange(m.Index - cut, m.Groups[1].Length)); cut += 4; return m.Groups[1].Value; });
        return new Block { Text = s, Bold = bold.ToArray() };
    }
}

/// 把排好版的译文画出来，或者只量一量有多高
static class Paper {
    static readonly Regex Number = new Regex(@"^[^\p{L}]*\d[^\p{L}]*\p{L}{0,2}$"); // 88.3、-0.5%、100K
    static float Gap(Font f) { return f.Size * 1.2f; } // 两列之间
    static SizeF Size(Graphics g, string s, Font f, int width, StringFormat how) { return g.MeasureString(s + "\u200b", f, width, how); }

    /// 从 room 顶上往下排，返回一共多高。ink 为空就只量不画；line 是表格线的颜色，为空就不画线
    public static float Flow(Graphics g, List<Block> page, RectangleF room, Font f, Font bold, StringFormat how, Brush ink, Color line) {
        float y = room.Y; int width = (int)room.Width;
        foreach (var p in page) {
            if (p != page[0]) y += f.Size * 0.5f;
            if (p.Table != null) { y += Grid(g, p.Table, room, y, f, bold, how, ink, line); continue; }
            var font = p.Head ? bold : f; var at = new RectangleF(room.X, y, room.Width, Math.Max(1, room.Bottom - y)); // 高度写成 0 会被当成不限高
            if (ink != null) {
                g.DrawString(p.Text, font, ink, at, how);
                if (p.Bold.Length > 0) Thicken(g, p, at, f, how, ink);
            }
            y += Size(g, p.Text, font, width, how).Height;
        }
        return y - room.Y;
    }
    /// 段落里的加粗：在同样的位置错开一点再描一遍，字的宽度不变，换行也就不变
    static void Thicken(Graphics g, Block p, RectangleF at, Font f, StringFormat how, Brush ink) {
        for (int i = 0; i < p.Bold.Length; i += 32) using (var where = new StringFormat(how)) { // 一次最多认 32 处
            where.SetMeasurableCharacterRanges(p.Bold.Skip(i).Take(32).ToArray()); var old = g.Save();
            using (var clip = new Region()) {
                clip.MakeEmpty(); foreach (var r in g.MeasureCharacterRanges(p.Text, f, at, where)) { clip.Union(r); r.Dispose(); }
                g.SetClip(clip, CombineMode.Intersect); at.X += f.Size * 0.045f; g.DrawString(p.Text, f, ink, at, how); at.X -= f.Size * 0.045f;
            }
            g.Restore(old);
        }
    }

    /// 表头有几行。第二行头一格空着、又没有数字的，也是表头
    static int Heads(Sheet t) { int n = 1; while (n < t.Rows.Count - 1 && t.Rows[n][0].Length == 0 && t.Rows[n].Count(c => c.Length > 0) > 1 && !t.Rows[n].Any(c => c.Any(char.IsDigit))) n++; return n; }
    /// 这一格往右占几列。两层表头里，上面那层的大标题后面空着的格子都归它
    static int Span(Sheet t, int heads, int n, int c) { int to = c + 1; if (n < heads - 1 && t.Rows[n][c].Length > 0) while (to < t.Cols && t.Rows[n][to].Length == 0 && t.Rows[n + 1][to].Length > 0) to++; return to - c; }
    static float[] Wants(Graphics g, Sheet t, Font f, Font bold, StringFormat how) {
        var w = new float[t.Cols]; int heads = Heads(t); var late = new List<Action>();
        for (int n = 0; n < t.Rows.Count; n++) for (int c = 0; c < t.Cols; c++) {
            string s = t.Rows[n][c]; if (s.Length == 0) continue; int at = c, span = Span(t, heads, n, c); float want = (float)Math.Ceiling(Size(g, Md.Soft(s), n < heads || Md.IsBold(s) ? bold : f, 99999, how).Width) + 2;
            if (span == 1) w[c] = Math.Max(w[c], want); else late.Add(() => { float less = want - w.Skip(at).Take(span).Sum() - Gap(f) * (span - 1); if (less > 0) for (int i = 0; i < span; i++) w[at + i] += less / span; }); // 占几列的最后算，不够宽才一起加宽
        }
        foreach (var a in late) a(); return w;
    }
    /// 所有表格都不折行的话，最宽要多宽
    public static float Wide(Graphics g, List<Block> page, Font f, Font bold, StringFormat how) {
        return page.Where(p => p.Table != null).Select(p => Wants(g, p.Table, f, bold, how).Sum() + Gap(f) * (p.Table.Cols - 1)).DefaultIfEmpty(0).Max();
    }
    /// 放不下时，窄的列先给足，宽的列平分剩下的，格子里自己换行
    static float[] Share(float[] want, float room) {
        if (want.Sum() <= room) return want;
        var o = want.ToArray(); int left = want.Length;
        foreach (int i in Enumerable.Range(0, want.Length).OrderBy(n => want[n])) { o[i] = Math.Max(8, Math.Min(want[i], room / left--)); room -= o[i]; }
        return o;
    }
    static float Grid(Graphics g, Sheet t, RectangleF room, float top, Font f, Font bold, StringFormat how, Brush ink, Color line) {
        float gap = Gap(f), pad = f.Size * 0.26f, y = top; int heads = Heads(t); var wide = Share(Wants(g, t, f, bold, how), room.Width - gap * (t.Cols - 1)); float all = wide.Sum() + gap * (t.Cols - 1);
        var number = Enumerable.Range(0, t.Cols).Select(c => { var own = t.Rows.Skip(heads).Select(r => Md.Soft(r[c])).Where(s => s.Length > 0).ToArray(); return own.Length > 0 && own.Count(s => Number.IsMatch(s)) > own.Length * 0.6; }).ToArray();
        using (var right = new StringFormat(how) { Alignment = StringAlignment.Far }) using (var mid = new StringFormat(how) { Alignment = StringAlignment.Center }) for (int n = 0; n < t.Rows.Count; n++) {
            var font = t.Rows[n].Select(s => n < heads || Md.IsBold(s) ? bold : f).ToArray(); var words = t.Rows[n].Select(Md.Soft).ToArray();
            var span = Enumerable.Range(0, t.Cols).Select(c => Span(t, heads, n, c)).ToArray(); var across = Enumerable.Range(0, t.Cols).Select(c => (int)Math.Ceiling(wide.Skip(c).Take(span[c]).Sum() + gap * (span[c] - 1))).ToArray();
            float high = Enumerable.Range(0, t.Cols).Max(c => Size(g, words[c], font[c], across[c], how).Height), x = room.X;
            for (int c = 0; c < t.Cols; x += wide[c++] + gap) if (ink != null && words[c].Length > 0) g.DrawString(words[c], font[c], ink, new RectangleF(x, y + pad, across[c], high + 1), span[c] > 1 ? mid : number[c] ? right : how); // 数字靠右，位数对得齐
            y += high + pad * 2;
            if (ink == null || line.IsEmpty || n == t.Rows.Count - 1) continue;
            using (var pen = new Pen(Color.FromArgb(n == heads - 1 ? 170 : 60, line), n == heads - 1 ? Math.Max(1.5f, f.Size / 14) : 1)) g.DrawLine(pen, room.X, y, room.X + all, y); // 表头下面粗一点
        }
        return y - top;
    }
}
