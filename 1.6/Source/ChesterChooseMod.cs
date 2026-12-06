using HarmonyLib;
using UnityEngine;
using Verse;

namespace ChesterChoose
{
    public class ChesterChooseMod : Mod
    {
        public static ChesterChooseSettings settings;

        public ChesterChooseMod(ModContentPack pack) : base(pack)
        {
            settings = GetSettings<ChesterChooseSettings>();
            new Harmony("ferny.ChesterChoose").PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var list = new Listing_Standard();
            list.Begin(inRect);

            if (list.ButtonText("CC_ResetToDefault".Translate()))
            {
                settings.drawBadEvents = true;
                settings.drawOtherEvents = true;
                settings.badEventsInAllHands = false;
                settings.cardDrawAmount = 3;
                settings.randomDeck = false;
                settings.allowSameEventTwice = true;
                settings.allowRedraws = false;
                settings.redrawAmount = 1;
                settings.blindDraws = false;
                settings.blindDrawAmount = 1;
                settings.showEventPointScores = true;
                settings.allowRedrawingBlindDraws = false;
            }

            list.Gap();
            list.Label("CC_DrawEventsOn".Translate());
            list.CheckboxLabeled("CC_DrawBadEvents".Translate(), ref settings.drawBadEvents);
            list.CheckboxLabeled("CC_DrawOtherEvents".Translate(), ref settings.drawOtherEvents);
            list.CheckboxLabeled("CC_BadEventsInAllHands".Translate(), ref settings.badEventsInAllHands);

            list.Gap();
            list.Label("CC_HowManyCards".Translate() + ": " + settings.cardDrawAmount);
            settings.cardDrawAmount = (int)list.Slider(settings.cardDrawAmount, 1, 5);

            list.Gap();
            list.Label("CC_ChesterDeckDesc".Translate());
            list.CheckboxLabeled("CC_RandomDeck".Translate(), ref settings.randomDeck);
            list.CheckboxLabeled("CC_AllowSameEventTwice".Translate(), ref settings.allowSameEventTwice);

            list.Gap();
            list.Label("CC_BlindDrawsDesc".Translate());
            list.CheckboxLabeled("CC_BlindDraws".Translate() + (settings.blindDraws ? ": " + settings.blindDrawAmount : ""), ref settings.blindDraws);
            if (settings.blindDraws)
            {
                settings.blindDrawAmount = (int)list.Slider(settings.blindDrawAmount, 1, 5);
            }

            list.Gap();
            list.Label("CC_RedrawsDesc".Translate());
            list.CheckboxLabeled("CC_Redraws".Translate() + (settings.allowRedraws ? ": " + settings.redrawAmount : ""), ref settings.allowRedraws);
            if (settings.allowRedraws)
            {
                settings.redrawAmount = (int)list.Slider(settings.redrawAmount, 1, 5);
            }

            list.Gap();
            list.CheckboxLabeled("CC_ShowEventPoints".Translate(), ref settings.showEventPointScores);
            if (settings.allowRedraws && settings.blindDraws)
            {
                list.CheckboxLabeled("CC_AllowRedrawingBlindDraws".Translate(), ref settings.allowRedrawingBlindDraws);
            }

            list.End();
            base.DoSettingsWindowContents(inRect);
        }

        public override string SettingsCategory() => Content.Name;

        public override void WriteSettings()
        {
            base.WriteSettings();
            State.EnsureDeckWindow();
        }
    }
}
