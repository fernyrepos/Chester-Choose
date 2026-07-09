using UnityEngine;
using Verse;

namespace ChesterChoose
{
    [HotSwappable]
    public class Window_ChesterDeck : Window
    {
        public override Vector2 InitialSize => new Vector2(100f, 160f);

        public Window_ChesterDeck()
        {
            draggable = true;
            closeOnClickedOutside = false;
            preventCameraMotion = false;
            doCloseButton = false;
            doCloseX = false;
            resizeable = false;
            forcePause = false;
            absorbInputAroundWindow = false;
            focusWhenOpened = false;
            closeOnCancel = false;
            doWindowBackground = false;
            drawShadow = false;
            soundClose = null;
            layer = WindowLayer.GameUI;
        }

        public override void SetInitialSizeAndPosition()
        {
            if (State.deckWindowPosition != Vector2.zero)
            {
                windowRect = new Rect(State.deckWindowPosition.x, State.deckWindowPosition.y, InitialSize.x, InitialSize.y);
            }
            else
            {
                windowRect = new Rect(UI.screenWidth - InitialSize.x - 20f, UI.screenHeight / 2f, InitialSize.x, InitialSize.y);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            State.deckWindowPosition = windowRect.position;
            var deckRect = new Rect(0, 20f, inRect.width, inRect.height - 20f);
            if (Widgets.ButtonImage(deckRect, Dialog_ChesterCards.ChesterDeck))
            {
                var list = State.GenerateRedrawCards(ChesterChooseMod.settings.blindDrawAmount, null);
                var dialog = new Dialog_ChesterCards(list, true, ChesterChooseMod.settings.allowRedraws ? ChesterChooseMod.settings.redrawAmount : 0, ChesterChooseMod.settings.blindDrawAmount);
                Find.WindowStack.Add(dialog);
            }
        }

        public override void PostClose()
        {
            State.ClearWindowReference(this);
        }
    }
}
