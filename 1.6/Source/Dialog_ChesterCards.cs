using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ChesterChoose
{
    [HotSwappable]
    [StaticConstructorOnStartup]
    public class Dialog_ChesterCards : Window
    {
        public static readonly Texture2D ChesterCard = ContentFinder<Texture2D>.Get("ChesterCard");
        public static readonly Texture2D ChesterCardFlipped = ContentFinder<Texture2D>.Get("ChesterCardFlipped");
        public static readonly Texture2D ChesterDeck = ContentFinder<Texture2D>.Get("ChesterDeck");
        public static readonly Texture2D Reroll = ContentFinder<Texture2D>.Get("Reroll");
        private class Card
        {
            public FiringIncident incident;
            public Rect currentRect;
            public Vector2 targetPos;
            public float animStartTime;
            public bool dealSoundPlayed;
            public bool isFlipped;
            public bool isFlipping;
            public float flipStartTime;
            public bool isSelected;
            public float selectStartTime;
            public bool fired;
        }

        private List<Card> cards;
        private bool isBlindDraw;
        private int redrawsLeft;
        private string headerText;
        private bool isReturning;
        private float returnStartTime;
        private List<FiringIncident> pendingRedrawIncidents;
        private int drawAmount;
        private CardPool cardPool;

        private const float CardWidth = 200f;
        private const float CardHeight = 319f;
        private const float CardSpacing = 20f;
        private const float DealDuration = 0.5f;
        private const float FlipDuration = 0.21f;
        private const float SelectDuration = 0.15f;
        public override Vector2 InitialSize
        {
            get
            {
                var cardsWidth = drawAmount * CardWidth + Mathf.Max(0, drawAmount - 1) * CardSpacing;
                return new Vector2(360f + cardsWidth, 520f);
            }
        }

        public Dialog_ChesterCards(List<FiringIncident> incidents, bool isBlindDraw, int redrawsLeft, int drawAmount, CardPool cardPool = CardPool.Any)
        {
            this.isBlindDraw = isBlindDraw;
            this.redrawsLeft = redrawsLeft;
            this.drawAmount = drawAmount;
            this.cardPool = cardPool;

            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnCancel = false;

            headerText = drawAmount == 1 ? ("CC_PickOneCard" + Rand.RangeInclusive(1, 10)).Translate() : ("CC_PickACard" + Rand.RangeInclusive(1, 10)).Translate();
            DealNewCards(incidents);
        }

        private void DealNewCards(List<FiringIncident> incidents)
        {
            cards = new List<Card>();
            for (int i = 0; i < incidents.Count; i++)
            {
                var newCard = new Card
                {
                    incident = incidents[i],
                    animStartTime = Time.realtimeSinceStartup + i * 0.15f
                };
                cards.Add(newCard);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            var portraitRect = new Rect(0f, 0, 280f, inRect.height);
            Widgets.DrawTextureFitted(portraitRect, Find.Storyteller.def.portraitLargeTex, 1.2f);

            Text.Anchor = TextAnchor.MiddleCenter;
            var headerRect = new Rect(0f, 0f, 280f, 60f);
            Text.Font = GameFont.Medium;
            Widgets.Label(headerRect, headerText);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            if (redrawsLeft > 0 && (!isBlindDraw || ChesterChooseMod.settings.allowRedrawingBlindDraws) && !isReturning && !cards.Any(c => c.isSelected))
            {
                var redrawBtnRect = new Rect(inRect.width - 50f, 60f, 28f, 28f);
                if (Widgets.ButtonImage(redrawBtnRect, Reroll))
                {
                    DefsOf.CC_RedrawCard.PlayOneShotOnCamera();
                    redrawsLeft--;
                    if (isBlindDraw)
                    {
                        pendingRedrawIncidents = State.GenerateBlindCards(drawAmount);
                    }
                    else
                    {
                        var original = cards.FirstOrDefault()?.incident;
                        pendingRedrawIncidents = State.GenerateRedrawCards(drawAmount, original, cardPool);
                    }
                    isReturning = true;
                    returnStartTime = Time.realtimeSinceStartup;
                    foreach (var card in cards)
                    {
                        card.isFlipping = false;
                    }
                }
            }

            var cardsAreaX = 280f;
            var cardsAreaWidth = inRect.width - cardsAreaX;
            var totalWidth = cards.Count * CardWidth + Mathf.Max(0, cards.Count - 1) * CardSpacing;
            var startX = cardsAreaX + (cardsAreaWidth - totalWidth) / 2f;
            var targetY = (inRect.height - CardHeight) / 2f;
            targetY += 20;
            foreach (var card in cards)
            {
                var index = cards.IndexOf(card);
                card.targetPos = new Vector2(startX + index * (CardWidth + CardSpacing), targetY);

                if (Time.realtimeSinceStartup < card.animStartTime && !isReturning)
                {
                    continue;
                }

                var startPos = new Vector2(cardsAreaX + cardsAreaWidth / 2f - CardWidth / 2f, inRect.height + CardHeight);

                var currentWidth = CardWidth;
                var currentX = 0f;
                var currentYPos = 0f;

                if (isReturning)
                {
                    var retT = Mathf.Clamp01((Time.realtimeSinceStartup - returnStartTime) / DealDuration);
                    var easeT = retT == 1f ? 1f : 1f - Mathf.Pow(2f, -10f * retT);
                    var curPos = Vector2.Lerp(card.targetPos, startPos, easeT);
                    currentX = curPos.x;
                    currentYPos = curPos.y;

                    if (retT >= 1f && index == cards.Count - 1)
                    {
                        isReturning = false;
                        DealNewCards(pendingRedrawIncidents);
                        break;
                    }
                }
                else if (card.isSelected)
                {
                    var selT = Mathf.Clamp01((Time.realtimeSinceStartup - card.selectStartTime) / SelectDuration);
                    var curPos = Vector2.Lerp(card.targetPos, startPos, selT);
                    currentX = curPos.x;
                    currentYPos = curPos.y;

                    if (selT >= 1f && !card.fired)
                    {
                        card.fired = true;
                        State.executingEvents.Add(card.incident);
                        try
                        {
                            Find.Storyteller.TryFire(card.incident);
                        }
                        catch (System.Exception ex)
                        {
                            Log.Error($"ChesterChoose: Exception firing {card.incident.def} incident: {ex}");
                        }
                        Close();
                    }
                }
                else
                {
                    if (!card.dealSoundPlayed)
                    {
                        DefsOf.CC_DealCard.PlayOneShotOnCamera();
                        card.dealSoundPlayed = true;
                    }

                    var dealT = Mathf.Clamp01((Time.realtimeSinceStartup - card.animStartTime) / DealDuration);
                    var easeT = dealT == 1f ? 1f : 1f - Mathf.Pow(2f, -10f * dealT);
                    var curPos = Vector2.Lerp(startPos, card.targetPos, easeT);
                    currentX = curPos.x;
                    currentYPos = curPos.y;

                    if (card.isFlipping)
                    {
                        var flipT = Mathf.Clamp01((Time.realtimeSinceStartup - card.flipStartTime) / FlipDuration);
                        if (flipT > 0.5f && !card.isFlipped)
                        {
                            card.isFlipped = true;
                        }
                        if (flipT >= 1f)
                        {
                            card.isFlipping = false;
                        }

                        currentWidth = CardWidth * (Mathf.Abs(flipT - 0.5f) * 2f);
                        currentX = curPos.x + (CardWidth - currentWidth) / 2f;
                    }
                }

                card.currentRect = new Rect(currentX, currentYPos, currentWidth, CardHeight);
                GUI.DrawTexture(card.currentRect, card.isFlipped ? ChesterCardFlipped : ChesterCard);

                if (card.isFlipped && !card.isFlipping && currentWidth > CardWidth * 0.9f)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    var incidentLabel = card.incident.def.label.CapitalizeFirst();
                    var height = Text.CalcHeight(incidentLabel, card.currentRect.width - 60);
                    var labelRect = new Rect(card.currentRect.x + 30, card.currentRect.y + (card.currentRect.height / 2f) - 20, card.currentRect.width - 60, height);
                    Widgets.Label(labelRect, incidentLabel);
                    if (ChesterChooseMod.settings.showEventPointScores && card.incident.parms.points > 0f)
                    {
                        Text.Font = GameFont.Small;
                        var pointsRect = new Rect(labelRect.x, labelRect.yMax, labelRect.width, 20);
                        Widgets.Label(pointsRect, "CC_Points".Translate(card.incident.parms.points));
                    }
                    Text.Anchor = TextAnchor.UpperLeft;
                }

                var dealFinished = Time.realtimeSinceStartup >= card.animStartTime + DealDuration;
                if (!card.isFlipping && !card.isSelected && !isReturning && dealFinished && Widgets.ButtonInvisible(card.currentRect) && !cards.Any(c => c.isSelected))
                {
                    if (!card.isFlipped)
                    {
                        card.isFlipping = true;
                        card.flipStartTime = Time.realtimeSinceStartup;
                        DefsOf.CC_FlipCard.PlayOneShotOnCamera();
                    }
                    else
                    {
                        card.isSelected = true;
                        card.selectStartTime = Time.realtimeSinceStartup;
                        DefsOf.CC_ChooseCard.PlayOneShotOnCamera();
                    }
                }
            }
        }
    }
}
