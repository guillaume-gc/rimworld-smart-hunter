using SmartHunter.DevTools;
using SmartHunter.Logic;
using RimWorld;
using UnityEngine;
using Verse;

namespace SmartHunter;

// The mod's settings: loads them at startup and draws the content of their window. HarmonyInit applies the patches.
// The game uses this class's name in the settings file's name: renaming it would reset the players' settings.
public class SmartHunterMod : Mod
{
    private const float ThresholdHoursStep = 0.25f;
    private const float SubSettingIndent = 12f;

    // Its animals can lick their wounds, which stops the bleeding: see Docs/behavior.md.
    private static readonly bool ZoologyIsActive =
        ModLister.GetActiveModWithIdentifier("com.abobashark.zoologymod", ignorePostfix: true) != null;

    // The player's settings, which the game saves.
    private static SmartHunterSettings playerSettings;

    // The settings of the test tools, never saved. Null when they are not used.
    private static SmartHunterSettings testSettings;

    // The settings that apply now: the only way to read them.
    public static SmartHunterSettings Settings => testSettings ?? playerSettings;

    public SmartHunterMod(ModContentPack content) : base(content)
    {
        playerSettings = GetSettings<SmartHunterSettings>();
    }

    // Replaces the settings that apply with the default ones, for the test tools to change, until DropTestSettings.
    internal static void UseTestSettings() => testSettings = new SmartHunterSettings();

    internal static void DropTestSettings() => testSettings = null;

    public override string SettingsCategory() => "SmartHunter.SettingsCategory".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        // This window shows and changes the player's settings, not those of a test.
        TestToolsWindow.EndTest();

        var listing = new Listing_Standard();
        listing.Begin(inRect);

        DoVersion(listing);

        listing.CheckboxLabeled("SmartHunter.LeaveBleedingPrey".Translate(), ref Settings.LeaveBleedingPrey,
            "SmartHunter.LeaveBleedingPrey.Tooltip".Translate());
        if (Settings.LeaveBleedingPrey)
        {
            DoBleedingSettings(listing);
        }

        listing.GapLine();

        listing.CheckboxLabeled("SmartHunter.LeaveDownedPrey".Translate(), ref Settings.LeaveDownedPrey,
            "SmartHunter.LeaveDownedPrey.Tooltip".Translate());
        listing.GapLine();

        DoUrgentHaulingSettings(listing);
        listing.GapLine();

        listing.CheckboxLabeled("SmartHunter.SlaughterSafely".Translate(), ref Settings.SlaughterSafely,
            "SmartHunter.SlaughterSafely.Tooltip".Translate());
        listing.CheckboxLabeled("SmartHunter.WaitForSlaughterSpot".Translate(), ref Settings.WaitForSlaughterSpot,
            "SmartHunter.WaitForSlaughterSpot.Tooltip".Translate());
        listing.GapLine();

        if (listing.ButtonText("SmartHunter.RestoreDefaults".Translate()))
        {
            Settings.RestoreDefaults();
        }

        if (Prefs.DevMode)
        {
            listing.GapLine();
            TestToolsWindow.DoOpenButton(listing);
        }

        listing.End();
    }

    // The game draws the mod's name just above the settings: the version comes first, to be right under it.
    private void DoVersion(Listing_Standard listing)
    {
        // The game no longer finds the mod's metadata if its folder was removed while the game runs.
        string version = Content.ModMetaData?.ModVersion;
        if (version.NullOrEmpty())
        {
            return;
        }

        GameFont previousFont = Text.Font;
        Color previousColor = GUI.color;
        Text.Font = GameFont.Tiny;
        GUI.color = ColoredText.SubtleGrayColor;

        listing.Label("SmartHunter.Version".Translate(version));

        GUI.color = previousColor;
        Text.Font = previousFont;
        listing.Gap();
    }

    // Only shown when hunters leave a prey that is bleeding out.
    private static void DoBleedingSettings(Listing_Standard listing)
    {
        float thresholdHours = Settings.ThresholdTicks / (float)GenDate.TicksPerHour;
        string thresholdKey = Settings.CountDowned ? "SmartHunter.Threshold" : "SmartHunter.ThresholdUntilDeath";
        listing.Label(thresholdKey.Translate(thresholdHours.ToString("0.##")));

        float minHours = SmartHunterSettings.MinThresholdTicks / (float)GenDate.TicksPerHour;
        float maxHours = SmartHunterSettings.MaxThresholdTicks / (float)GenDate.TicksPerHour;
        float sliderHours = listing.Slider(thresholdHours, minHours, maxHours);

        float roundedHours = Mathf.Round(sliderHours / ThresholdHoursStep) * ThresholdHoursStep;
        Settings.ThresholdTicks = Mathf.RoundToInt(roundedHours * GenDate.TicksPerHour);

        listing.CheckboxLabeled("SmartHunter.CountDowned".Translate(), ref Settings.CountDowned,
            "SmartHunter.CountDowned.Tooltip".Translate());

        if (ZoologyIsActive)
        {
            listing.Label("SmartHunter.ZoologyWarning".Translate());
        }
    }

    // Greyed out without Allow Tool, with the reason: these settings then have no effect.
    private static void DoUrgentHaulingSettings(Listing_Standard listing)
    {
        Color previousColor = GUI.color;
        if (!UrgentHauling.IsActive)
        {
            listing.Label("SmartHunter.UrgentHauling.NeedsAllowTool".Translate());
            GUI.color = ColoredText.SubtleGrayColor;
        }

        listing.Label("SmartHunter.UrgentHauling".Translate());
        GUI.color = previousColor;

        DoGroupCheckbox(listing, UrgentHaulingGroups.DesignatedPrey, "SmartHunter.UrgentHauling.DesignatedPrey");
        DoGroupCheckbox(listing, UrgentHaulingGroups.WildAnimals, "SmartHunter.UrgentHauling.WildAnimals");
        DoGroupCheckbox(listing, UrgentHaulingGroups.ColonyAnimals, "SmartHunter.UrgentHauling.ColonyAnimals");
        DoGroupCheckbox(listing, UrgentHaulingGroups.Insectoids, "SmartHunter.UrgentHauling.Insectoids");
        DoGroupCheckbox(listing, UrgentHaulingGroups.OtherFactionAnimals, "SmartHunter.UrgentHauling.OtherFactionAnimals");

        DoUrgentHaulingCheckbox(listing, "SmartHunter.UrgentHauling.DoNotHaulRotten", ref Settings.DoNotHaulRottenUrgently,
            tooltipKey: "SmartHunter.UrgentHauling.DoNotHaulRotten.Tooltip");
        if (Settings.DoNotHaulRottenUrgently)
        {
            DoUrgentHaulingCheckbox(listing, "SmartHunter.UrgentHauling.UnmarkWhenRotten", ref Settings.UnmarkWhenRotten,
                SubSettingIndent, "SmartHunter.UrgentHauling.UnmarkWhenRotten.Tooltip");
        }
    }

    private static void DoGroupCheckbox(Listing_Standard listing, UrgentHaulingGroups group, string labelKey)
    {
        bool isOn = Settings.IsHauledUrgently(group);
        DoUrgentHaulingCheckbox(listing, labelKey, ref isOn, SubSettingIndent);
        Settings.SetHauledUrgently(group, isOn);
    }

    // Drawn without the listing's own checkbox, which cannot be disabled.
    private static void DoUrgentHaulingCheckbox(
        Listing_Standard listing, string labelKey, ref bool isOn, float indent = 0f, string tooltipKey = null)
    {
        bool isDisabled = !UrgentHauling.IsActive;
        Rect rect = listing.GetRect(Text.LineHeight);
        rect.xMin += indent;
        if (!isDisabled)
        {
            Widgets.DrawHighlightIfMouseover(rect);
        }

        if (tooltipKey != null)
        {
            TooltipHandler.TipRegion(rect, tooltipKey.Translate());
        }

        Color previousColor = GUI.color;
        if (isDisabled)
        {
            GUI.color = ColoredText.SubtleGrayColor;
        }

        Widgets.CheckboxLabeled(rect, labelKey.Translate(), ref isOn, isDisabled);

        GUI.color = previousColor;
        listing.Gap(listing.verticalSpacing);
    }
}
