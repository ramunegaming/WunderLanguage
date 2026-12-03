namespace WunderLanguage.Host.Packs
{
    public static class PackRegistry
    {
        public const string ZeldaGameId = "zelda";
        public const string FfviGameId = "ffvi";
        public const string PmGameId = "papermario";
        public const string Kh3dGameId = "kh3d";
        // revert p4-skeleton: Persona 4 Golden (native PC). Structure-only
        // pack - content owed to the leg-1 corpus. Retargeted same-day
        // from the Persona 5 skeleton (supersedes revert p5-skeleton:
        // user owns P4G on Steam - no P5 purchase for testing).
        public const string Persona4GameId = "persona4";
        public static string DefaultGameId => ZeldaGameId;
        public static IPack Current { get; private set; } = Zelda.ZeldaPackInstance.Shared;
        public static bool IsKnown(string gameId) => Resolve(gameId) is not UniversalPackInstance;
        // Session hook (called once at controller Start): window titles carry ROM names
        // (Zelda_no_Densetsu..._-_Snes9x...). Unknown games get universals-only, never wrong-pack guesses.
        public static IPack Resolve(string gameId)
        {
            string u = (gameId ?? "").ToUpperInvariant();
            if (u.Contains("ZELDA") || u.Contains("DENSETSU")) return Zelda.ZeldaPackInstance.Shared;
            if (u.Contains("FFVI") || u.Contains("FANTASY_VI")) return FFVI.FfviPackInstance.Shared;
            if (u.Contains("PAPERMARIO") || u.Contains("ペーパーマリオ") || u.Contains("G8MJ01")) return PaperMario.PaperMarioPackInstance.Shared;
            // revert title-post: KH3D routes on window-title identity
            // ("Azahar 2126.2 | KINGDOM HEARTS 3D"). Separator-folded so
            // spaces / underscores / dashes all hit the same token - the
            // same evidence class as the ROM-name routing above.
            string k = u.Replace("-", "").Replace("_", "").Replace(" ", "");
            if (k.Contains("KINGDOMHEARTS", System.StringComparison.Ordinal)) return Kh3d.Kh3dPackInstance.Shared;
            // revert p4-skeleton: Persona 4 Golden routes on window-title
            // identity, separator-folded like KH3D so "Persona 4 Golden" /
            // "Persona4Golden" / "PERSONA_4" all hit the same token (the
            // folded "PERSONA4GOLDEN" contains PERSONA4). PROVISIONAL:
            // leg 1 measures the exact native-PC window title and adjusts
            // this line if it differs. Behavior-neutral either way - the
            // pack mirrors the universal baseline until its corpus fills
            // content, so a miss costs nothing (universal fallback is the
            // identical behavior) and a hit costs nothing today.
            // Retargeted same-day from the Persona 5 skeleton (supersedes
            // revert p5-skeleton: user owns P4G on Steam).
            if (k.Contains("PERSONA4", System.StringComparison.Ordinal)) return Persona4.Persona4PackInstance.Shared;
            return UniversalPackInstance.Shared;
        }
        public static void SetSession(string gameId) { Current = Resolve(gameId); try { FileLogger.Log($"[pack] session {gameId} -> {Current.GameId}"); } catch { } }
        public static void SetCurrent(IPack pack) { try { Current = pack; FileLogger.Log($"[pack] content switch -> {pack.GameId}"); } catch { } }
        // Content fingerprinting (fullscreen-proof identity): sustained proper-noun votes
        // overrule stale titles. Ties/zero keep current (sticky). Generic words never qualify.
        public static IPack? ScoreContent(string text)
        {
            try
            {
                if (string.IsNullOrEmpty(text)) return null;
                int z = 0, f = 0, p = 0;
                foreach (var s in Zelda.ZeldaPack.Signatures) if (text.Contains(s, System.StringComparison.Ordinal)) z++;
                foreach (var s in FFVI.FfviPack.Signatures) if (text.Contains(s, System.StringComparison.Ordinal)) f++;
                foreach (var s in PaperMario.PaperMarioPack.Signatures) if (text.Contains(s, System.StringComparison.Ordinal)) p++;
                if (f >= 2 && f > z && f > p) return FFVI.FfviPackInstance.Shared;
                if (z >= 2 && z > f && z > p) return Zelda.ZeldaPackInstance.Shared;
                if (p >= 2 && p > z && p > f) return PaperMario.PaperMarioPackInstance.Shared;
                return null;
            }
            catch { return null; }
        }
    }
}