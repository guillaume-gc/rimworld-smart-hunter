using RimWorld;
using UnityEngine;
using Verse;

namespace SmartHunter;

// The tab of a killing spot where the player chooses the animals to kill there, with the same list as the game's pens.
public class ITab_KillingSpot : ITab
{
    private const float Padding = 10f;
    private const float ButtonHeight = 26f;

    // The game draws the tab's close button above the content.
    private const float TopMargin = 18f;

    private readonly ThingFilterUI.UIState listState = new();

    public ITab_KillingSpot()
    {
        size = new Vector2(300f, 480f);

        // The game's own text: "Animals".
        labelKey = "TabPenAnimals";
    }

    public override void OnOpen()
    {
        base.OnOpen();
        listState.quickSearch.Reset();
    }

    protected override void FillTab()
    {
        if (SelThing is not Building_KillingSpot spot)
        {
            return;
        }

        bool acceptedFireAnimals = spot.AcceptsFireAnimals;

        Rect rect = new Rect(Vector2.zero, size).ContractedBy(Padding);
        rect.yMin += TopMargin;
        var button = new Rect(rect.x, rect.y, rect.width, ButtonHeight);
        if (Widgets.ButtonText(button, "SmartHunter.KillingSpot.OnlyExploding".Translate()))
        {
            spot.AcceptOnlyFireAnimals();
        }

        rect.yMin = button.yMax + Padding;
        ThingFilterUI.DoThingFilterConfigWindow(rect, listState, spot.AcceptedAnimals, KillingSpot.EveryAnimal,
            forceHideHitPointsConfig: true, forceHideQualityConfig: true, map: spot.Map);

        // Only once, not at each box that is ticked.
        if (!acceptedFireAnimals && spot.AcceptsFireAnimals)
        {
            spot.WarnAboutExplosions();
        }
    }
}
