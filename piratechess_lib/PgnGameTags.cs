using System.Text.RegularExpressions;

namespace piratechess_lib
{
    /// <summary>
    /// Header values derived from the finished movetext or from Chessable's line data: the result
    /// (<c>[Result]</c> = marker at the end of the movetext) and the mainline half-move count (<c>[PlyCount]</c>).
    /// Reported 2026-12-01 from ChessBase 18 (release 0.38): the "Result" column showed "Line" (= "*") for the
    /// model games instead of 0-1, and the "Moves" column stayed empty for every game.
    /// Ported from piratechess_docker 377c590.
    /// </summary>
    internal static partial class PgnGameTags
    {
        /// <summary>Chessable's <c>game.result</c> as PGN result. Repertoire lines carry "*", model games the real
        /// result. Anything unknown (empty, null, garbage) becomes "*" — the value goes into the header AND is
        /// the last token of the movetext.</summary>
        internal static string NormalizeResult(string? result)
            => (result ?? "").Trim().Replace(" ", "") switch
            {
                "1-0" => "1-0",
                "0-1" => "0-1",
                "1/2-1/2" or "½-½" or "1/2" or "½" => "1/2-1/2",
                _ => "*",
            };

        /// <summary>Half-moves of the mainline in the finished movetext: comments and (nested) variations are
        /// skipped; counted are SAN moves without move numbers, NAGs, the null move "--" and result markers.</summary>
        internal static int CountMainlinePlies(string? moveText)
        {
            if (string.IsNullOrEmpty(moveText)) return 0;
            int plies = 0, depth = 0, i = 0, n = moveText.Length;
            var token = new System.Text.StringBuilder();
            void Flush()
            {
                if (token.Length == 0) return;
                var t = MoveNumberPrefix().Replace(token.ToString(), "");
                token.Clear();
                if (SanPattern().IsMatch(t)) plies++;
            }
            while (i < n)
            {
                char c = moveText[i];
                if (c == '{')
                {
                    Flush();
                    int close = moveText.IndexOf('}', i + 1);
                    i = close < 0 ? n : close + 1;
                }
                else if (c == '(') { Flush(); depth++; i++; }
                else if (c == ')') { Flush(); if (depth > 0) depth--; i++; }
                else if (char.IsWhiteSpace(c)) { Flush(); i++; }
                else { if (depth == 0) token.Append(c); i++; }
            }
            Flush();
            return plies;
        }

        // "12." / "12..." / "12…" in front of the move (also glued on: "12.e4").
        [GeneratedRegex(@"\A\d+(?:\.+|…)")]
        private static partial Regex MoveNumberPrefix();

        // SAN move (no null move): piece move, pawn move/capture with optional promotion, castling; check/mate
        // and annotation suffixes allowed.
        [GeneratedRegex(@"\A(?:[KQRBN][a-h]?[1-8]?x?[a-h][1-8]|[a-h](?:x?[a-h])?[1-8](?:=?[QRBNqrbn])?|O-O(?:-O)?|0-0(?:-0)?)[+#!?]{0,3}\z")]
        private static partial Regex SanPattern();
    }
}
