using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ChesterChoose
{
    [HotSwappable]
    public class Dialog_ChesterSettings : Window
    {
        public override Vector2 InitialSize => new Vector2(860f, 600f);
        private const float PortraitWidth = 310f;
        private const float Spacing = 24f;
        private const float ResetWidth = 140f;
        private const float ButtonHeight = 32f;
        private Page_SelectStoryteller storytellerPage;

        public Dialog_ChesterSettings(Page_SelectStoryteller storytellerPage = null)
        {
            this.storytellerPage = storytellerPage;
            doCloseX = false;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnAccept = false;
            this.layer = WindowLayer.Super;
        }

        public override void DoWindowContents(Rect inRect)
        {
            var settings = ChesterChooseMod.settings;

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(0f, 10f, inRect.width, 42f), "CC_SettingsTitle".Translate());
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            var portraitRect = new Rect(10f, 60f, PortraitWidth, 420f);
            var settingsRect = new Rect(portraitRect.xMax + Spacing, 60f, inRect.width - PortraitWidth - Spacing - 20f, 420f);

            Widgets.DrawTextureFitted(portraitRect, Find.Storyteller.def.portraitLargeTex, 1f);

            var resetRect = new Rect(settingsRect.xMax - ResetWidth, settingsRect.y, ResetWidth, 30f);
            if (Widgets.ButtonText(resetRect, "CC_ResetToDefault".Translate()))
            {
                ResetSettingsToDefault(settings);
            }

            var currentY = settingsRect.y + 20f;
            Widgets.Label(new Rect(settingsRect.x, currentY, settingsRect.width, 24f), "CC_DrawEventsOn".Translate());
            currentY += 24f;

            var badRect = new Rect(settingsRect.x, currentY, 125f, 30f);
            settings.drawBadEvents = DrawCheckbox(badRect, "CC_DrawBadEvents".Translate(), settings.drawBadEvents);

            var otherRect = new Rect(settingsRect.x + 130f, currentY, 140f, 30f);
            settings.drawOtherEvents = DrawCheckbox(otherRect, "CC_DrawOtherEvents".Translate(), settings.drawOtherEvents);

            var allHandsRect = new Rect(settingsRect.x + 275f, currentY - 5f, settingsRect.width - 275f, 40f);
            settings.badEventsInAllHands = DrawCheckbox(allHandsRect, "CC_BadEventsInAllHands".Translate(), settings.badEventsInAllHands);

            currentY += 35f;
            Widgets.Label(new Rect(settingsRect.x, currentY, settingsRect.width, 24f), "CC_HowManyCards".Translate());
            currentY += 28f;

            var sliderRect = new Rect(settingsRect.x, currentY, settingsRect.width - 50, 16f);
            settings.cardDrawAmount = (int)Widgets.HorizontalSlider(sliderRect, settings.cardDrawAmount, 1, 5, roundTo: 1f);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperCenter;
            var textRect = new Rect(settingsRect.x, currentY + 20f, sliderRect.width, 16f);
            Widgets.Label(textRect, "CC_CardsLabel".Translate(settings.cardDrawAmount));
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            currentY += 45f;
            Widgets.Label(new Rect(settingsRect.x, currentY, settingsRect.width, 48f), "CC_ChesterDeckDesc".Translate());
            currentY += 50f;

            var randomRect = new Rect(settingsRect.x, currentY, 120f, 30f);
            settings.randomDeck = DrawCheckbox(randomRect, "CC_RandomDeck".Translate(), settings.randomDeck);

            var allowSameRect = new Rect(settingsRect.x + 160f, currentY - 5, 300f, 40f);
            settings.allowSameEventTwice = DrawCheckbox(allowSameRect, "CC_AllowSameEventTwice".Translate(), settings.allowSameEventTwice);

            currentY += 40f;
            Widgets.Label(new Rect(settingsRect.x, currentY, settingsRect.width, 48f), "CC_BlindDrawsDesc".Translate());
            currentY += 50f;

            var blindRect = new Rect(settingsRect.x, currentY, 150f, 30f);
            settings.blindDraws = DrawCheckbox(blindRect, "CC_BlindDraws".Translate(), settings.blindDraws);

            if (settings.blindDraws)
            {
                var blindSliderRect = new Rect(settingsRect.x + 170f, currentY, 250f, 16f);
                settings.blindDrawAmount = (int)Widgets.HorizontalSlider(blindSliderRect, settings.blindDrawAmount, 1, 5, roundTo: 1f);

                Text.Font = GameFont.Tiny;
                var key = settings.blindDrawAmount == 1 ? "CC_BlindDrawLabel" : "CC_BlindDrawLabelPlural";
                var blindTextRect = new Rect(settingsRect.x + 170f, currentY + 20f, 200f, 20f);
                Widgets.Label(blindTextRect, key.Translate(settings.blindDrawAmount));
                Text.Font = GameFont.Small;
            }

            currentY += 40f;
            Widgets.Label(new Rect(settingsRect.x, currentY, settingsRect.width, 48f), "CC_RedrawsDesc".Translate());
            currentY += 50f;

            var redrawsRect = new Rect(settingsRect.x, currentY, 120f, 30f);
            settings.allowRedraws = DrawCheckbox(redrawsRect, "CC_Redraws".Translate(), settings.allowRedraws);

            if (settings.allowRedraws)
            {
                var redrawSliderRect = new Rect(settingsRect.x + 170f, currentY, 250f, 16f);
                settings.redrawAmount = (int)Widgets.HorizontalSlider(redrawSliderRect, settings.redrawAmount, 1, 5, roundTo: 1f);

                Text.Font = GameFont.Tiny;
                var key = settings.redrawAmount == 1 ? "CC_RedrawsLabel" : "CC_RedrawsLabelPlural";
                var redrawTextRect = new Rect(settingsRect.x + 140f, currentY + 20f, 200f, 20f);
                Widgets.Label(redrawTextRect, key.Translate(settings.redrawAmount));
                Text.Font = GameFont.Small;
            }

            currentY += 45f;
            var pointsRect = new Rect(settingsRect.x, currentY, 220f, 30f);
            settings.showEventPointScores = DrawCheckbox(pointsRect, "CC_ShowEventPoints".Translate(), settings.showEventPointScores);

            if (settings.allowRedraws && settings.blindDraws)
            {
                var allowRedrawBlindRect = new Rect(settingsRect.x + 230f, currentY, 280f, 30f);
                settings.allowRedrawingBlindDraws = DrawCheckbox(allowRedrawBlindRect, "CC_AllowRedrawingBlindDraws".Translate(), settings.allowRedrawingBlindDraws);
            }

            var bottomY = inRect.height - 45f;

            var backBtnRect = new Rect(10f, bottomY, 110f, ButtonHeight);
            if (Widgets.ButtonText(backBtnRect, "GoBack".Translate()))
            {
                Close();
            }

            var nextBtnRect = new Rect(inRect.width - 120f, bottomY, 110f, ButtonHeight);
            var nextLabel = storytellerPage != null ? "Next".Translate() : "CloseButton".Translate();
            if (Widgets.ButtonText(nextBtnRect, nextLabel))
            {
                if (storytellerPage != null)
                {
                    storytellerPage.DoNext();
                }
                Close();
            }

            var descTextRect = new Rect(nextBtnRect.x - 360f, bottomY - 2f, 340f, 36f);
            Text.Anchor = TextAnchor.MiddleRight;
            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            Widgets.Label(descTextRect, "CanChangeStorytellerSettingsDuringPlay".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private bool DrawCheckbox(Rect rect, string label, bool value)
        {
            var iconSize = 24f;
            var iconRect = new Rect(rect.x, rect.y + (rect.height - iconSize) / 2f, iconSize, iconSize);
            var textRect = new Rect(rect.x + iconSize + 8f, rect.y, rect.width - iconSize - 8f, rect.height);

            var originalColor = GUI.color;
            GUI.color = value ? Color.green : Color.red;
            GUI.DrawTexture(iconRect, value ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
            GUI.color = originalColor;

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(textRect, label);
            Text.Anchor = TextAnchor.UpperLeft;

            if (Widgets.ButtonInvisible(rect))
            {
                SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
                return !value;
            }
            return value;
        }

        private void ResetSettingsToDefault(ChesterChooseSettings settings)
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
            settings.showEventPointScores = false;
            settings.allowRedrawingBlindDraws = false;
        }

        public override void PostClose()
        {
            base.PostClose();
            ChesterChooseMod.settings.Write();
            State.EnsureDeckWindow();
        }
    }
}
