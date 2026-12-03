namespace WunderLanguage.Host.Packs.Persona4
{
    // Persona 4 Golden (native PC - the FIRST modern-fullscreen/DirectX
    // capture path in the fleet; onboarding leg 1 pending). Retargeted
    // same-day 2026-12-02 from the Persona 5 skeleton: the user owns
    // P4G on Steam, so buying P5 purely for testing would add cost but
    // no extra test value - P4G is still a native DirectX PC game and
    // doubles as the same first-modern-fullscreen capture-path test.
    // Structure-only skeleton: every member mirrors the UniversalPack
    // neutral baseline, so behavior is byte-identical to the
    // unknown-game path until the leg-1 corpus fills content. NO
    // declared content from guesses or web images (standing rule:
    // title-match / fixups / layouts are measured from the leg-1 corpus,
    // never cited from anywhere else). Revert: revert p4-skeleton
    // (supersedes revert p5-skeleton - delete this file + PackRegistry's
    // Persona4GameId const and Resolve branch + SimReplay's filename
    // branch).
    public static class Persona4Pack
    {
        // Empty until leg 1 measures the corpus (never guessed).
        public static readonly (string from, string to)[] OcrFixups = { };
        public static readonly (string from, string to)[] DisplayFixups = { };

        // Title content is owed to leg 1 (no guessed title match): empty
        // marker / FullTitle / TitleMap / LatinTitleForms block the
        // logo-read, quiet-post and title-fixup paths exactly as
        // UniversalPack does - the card machinery simply never fires.
        public const string TitleMarker = "";
        public const string FullTitle = "";
        public static readonly (string ja, string en)[] TitleMap = { };
        public static readonly string[] LatinTitleForms = System.Array.Empty<string>();
        public const bool TitleLogoUnreadable = false;

        public static bool IsTransitionBlend(string text) => false;
        public static string ApplySweepFixups(string fixed_) => fixed_;
        public static string ApplyGuardFixups(string fixed_) => fixed_;
        public static string ApplyDaughterFixups(string fixed_) => fixed_;
        public static string ApplySacrificeFixups(string fixed_) => fixed_;
        public static string ApplyDecisionFixups(string fixed_) => fixed_;
        public static string ApplyRewardFixups(string fixed_) => fixed_;
        public static string ApplyButtonContextFixups(string fixed_) => fixed_;
        public static string ApplyVoiceTailFixups(string fixed_) => fixed_;
        public static string? ApplyTitleFixup(string japaneseSource) => null;
        public static string ApplyEnNounFixups(string english, string japaneseSource) => english;
        public static string ApplyGameOverRowFixups(string p) => p;

        // Universal baseline chrome rules apply verbatim (never a hand
        // guess) - same delegation as Kh3dPack.
        public static bool IsMenuHeaderRow(string ascii) => UniversalPack.IsMenuHeaderRow(ascii);
        public const bool KeepSpeakerBrackets = false;

        // Window-title routing only (PackRegistry.Resolve); content
        // fingerprinting stays untouched - ScoreContent has no persona4
        // votes until declared content exists.
        public static readonly string[] Signatures = System.Array.Empty<string>();
        public static readonly string[] BattleCommands = System.Array.Empty<string>();
        public static readonly string[] MonsterVocabulary = System.Array.Empty<string>();
        public static readonly string[] ItemVocabulary = System.Array.Empty<string>();
        public static readonly string[] WeaponLabels = System.Array.Empty<string>();
        public static readonly (string ja, string en)[] BattleGlossary = System.Array.Empty<(string ja, string en)>();
        public static readonly (string ja, string en)[] NameGlossary = System.Array.Empty<(string ja, string en)>();
    }

    public sealed class Persona4PackInstance : Packs.IPack
    {
        public static readonly Persona4PackInstance Shared = new();
        public string GameId => Packs.PackRegistry.Persona4GameId;
        public System.Collections.Generic.IReadOnlyList<(string from, string to)> OcrFixups => Persona4Pack.OcrFixups;
        public System.Collections.Generic.IReadOnlyList<(string from, string to)> DisplayFixups => Persona4Pack.DisplayFixups;
        public string TitleMarker => Persona4Pack.TitleMarker;
        public string FullTitle => Persona4Pack.FullTitle;
        public System.Collections.Generic.IReadOnlyList<string> LatinTitleForms => Persona4Pack.LatinTitleForms;
        public bool TitleLogoUnreadable => Persona4Pack.TitleLogoUnreadable;
        public System.Collections.Generic.IReadOnlyList<(string ja, string en)> TitleMap => Persona4Pack.TitleMap;
        public bool IsTransitionBlend(string text) => Persona4Pack.IsTransitionBlend(text);
        public string ApplySweepFixups(string fixed_) => Persona4Pack.ApplySweepFixups(fixed_);
        public string ApplyGuardFixups(string fixed_) => Persona4Pack.ApplyGuardFixups(fixed_);
        public string ApplyDaughterFixups(string fixed_) => Persona4Pack.ApplyDaughterFixups(fixed_);
        public string ApplySacrificeFixups(string fixed_) => Persona4Pack.ApplySacrificeFixups(fixed_);
        public string ApplyDecisionFixups(string fixed_) => Persona4Pack.ApplyDecisionFixups(fixed_);
        public string ApplyRewardFixups(string fixed_) => Persona4Pack.ApplyRewardFixups(fixed_);
        public string ApplyButtonContextFixups(string fixed_) => Persona4Pack.ApplyButtonContextFixups(fixed_);
        public string ApplyVoiceTailFixups(string fixed_) => Persona4Pack.ApplyVoiceTailFixups(fixed_);
        public string? ApplyTitleFixup(string japaneseSource) => Persona4Pack.ApplyTitleFixup(japaneseSource);
        public string ApplyEnNounFixups(string english, string japaneseSource) => Persona4Pack.ApplyEnNounFixups(english, japaneseSource);
        public string ApplyGameOverRowFixups(string p) => Persona4Pack.ApplyGameOverRowFixups(p);
        public bool IsMenuHeaderRow(string ascii) => Persona4Pack.IsMenuHeaderRow(ascii);
        public bool KeepSpeakerBrackets => Persona4Pack.KeepSpeakerBrackets;
        public System.Collections.Generic.IReadOnlyList<string> Signatures => Persona4Pack.Signatures;
        public System.Collections.Generic.IReadOnlyList<string> BattleCommands => Persona4Pack.BattleCommands;
        public System.Collections.Generic.IReadOnlyList<string> MonsterVocabulary => Persona4Pack.MonsterVocabulary;
        public System.Collections.Generic.IReadOnlyList<string> ItemVocabulary => Persona4Pack.ItemVocabulary;
        public System.Collections.Generic.IReadOnlyList<string> WeaponLabels => Persona4Pack.WeaponLabels;
        public System.Collections.Generic.IReadOnlyList<(string ja, string en)> BattleGlossary => Persona4Pack.BattleGlossary;
        public System.Collections.Generic.IReadOnlyList<(string ja, string en)> NameGlossary => Persona4Pack.NameGlossary;
        // Vision item 3 calibration: neutral (nothing tuned for this game).
        public double BoxScoreThreshold => 0.0;
        public double BoxInsetPx => 0.0;
        public double NmsIou => 1.0;
        public double FontScale => 1.0;
        public bool TryInventoryLayout(string jaJoined, string enJoined, out Packs.InventoryLayout layout) { layout = null!; return false; }
        // No declared title menu until leg 1 measures one -> the
        // description-variation path is never entered (universal path).
        public DescriptionDecisionLayout? DescriptionDecision => null;
        // DescriptionDecisions deliberately NOT overridden: the IPack
        // default derives from DescriptionDecision above (null -> empty),
        // the same single path UniversalPackInstance flows through.
    }
}
