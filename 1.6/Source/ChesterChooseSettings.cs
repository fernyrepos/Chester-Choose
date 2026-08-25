using Verse;

namespace ChesterChoose
{
    public class ChesterChooseSettings : ModSettings
    {
        public bool drawBadEvents = true;
        public bool drawOtherEvents = true;
        public bool badEventsInAllHands = false;
        public int cardDrawAmount = 3;
        public bool randomDeck = false;
        public bool allowSameEventTwice = true;
        public bool allowRedraws = false;
        public int redrawAmount = 1;
        public bool blindDraws = false;
        public int blindDrawAmount = 1;
        public bool showEventPointScores = false;
        public bool allowRedrawingBlindDraws = false;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref drawBadEvents, "drawBadEvents", true);
            Scribe_Values.Look(ref drawOtherEvents, "drawOtherEvents", true);
            Scribe_Values.Look(ref badEventsInAllHands, "badEventsInAllHands", false);
            Scribe_Values.Look(ref cardDrawAmount, "cardDrawAmount", 3);
            Scribe_Values.Look(ref randomDeck, "randomDeck", false);
            Scribe_Values.Look(ref allowSameEventTwice, "allowSameEventTwice", true);
            Scribe_Values.Look(ref allowRedraws, "allowRedraws", false);
            Scribe_Values.Look(ref redrawAmount, "redrawAmount", 1);
            Scribe_Values.Look(ref blindDraws, "blindDraws", false);
            Scribe_Values.Look(ref blindDrawAmount, "blindDrawAmount", 1);
            Scribe_Values.Look(ref showEventPointScores, "showEventPointScores", false);
            Scribe_Values.Look(ref allowRedrawingBlindDraws, "allowRedrawingBlindDraws", false);
        }
    }
}
