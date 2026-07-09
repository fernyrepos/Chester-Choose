using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ChesterChoose
{
    public static class State
    {
        public static HashSet<FiringIncident> executingEvents = new HashSet<FiringIncident>();
        public static Vector2 deckWindowPosition = Vector2.zero;
        private static Window_ChesterDeck deckWindow;

        public static void ExposeData()
        {
            Scribe_Values.Look(ref deckWindowPosition, "deckWindowPosition", Vector2.zero);
        }

        public static void Clear()
        {
            executingEvents = new HashSet<FiringIncident>();
            if (deckWindow != null)
            {
                deckWindow.Close();
                deckWindow = null;
            }
        }

        public static void ClearWindowReference(Window_ChesterDeck expected)
        {
            if (deckWindow == expected)
            {
                deckWindow = null;
            }
        }

        public static void EnsureDeckWindow()
        {
            if (Find.Storyteller?.def != DefsOf.CC_ChesterChoose || !ChesterChooseMod.settings.blindDraws || Current.ProgramState != ProgramState.Playing)
            {
                if (deckWindow != null)
                {
                    deckWindow.Close();
                    deckWindow = null;
                }
                return;
            }

            if (deckWindow != null)
            {
                return;
            }

            deckWindow = new Window_ChesterDeck();
            Find.WindowStack.Add(deckWindow);
        }

        public static List<FiringIncident> GenerateRedrawCards(int drawAmount, FiringIncident originalIncident = null)
        {
            var list = new List<FiringIncident>();
            if (originalIncident != null)
            {
                list.Add(originalIncident);
            }

            var useRandomDeck = ChesterChooseMod.settings.randomDeck;
            var originalDef = Find.Storyteller.def;
            if (useRandomDeck)
            {
                Find.Storyteller.def = DefsOf.Randy;
                Find.Storyteller.Notify_DefChanged();
            }

            var targets = Find.Storyteller.AllIncidentTargets;
            var savedStates = new Dictionary<IIncidentTarget, StoryState>();
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                var stateCopy = new StoryState(t);
                t.StoryState.CopyTo(stateCopy);
                savedStates[t] = stateCopy;
            }

            var originalQueue = Find.Storyteller.incidentQueue;
            Find.Storyteller.incidentQueue = new IncidentQueue();
            var ticksGameStart = Find.TickManager.TicksGame;
            var safetyLimit = 5000;

            while (list.Count < drawAmount && safetyLimit > 0)
            {
                safetyLimit--;
                Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + 1000);
                foreach (var incident in Find.Storyteller.MakeIncidentsForInterval())
                {
                    if (!ChesterChooseMod.settings.allowSameEventTwice && list.Any(i => i.def == incident.def))
                    {
                        continue;
                    }
                    list.Add(incident);
                    if (list.Count >= drawAmount)
                    {
                        break;
                    }
                }
            }

            Find.TickManager.DebugSetTicksGame(ticksGameStart);
            Find.Storyteller.incidentQueue = originalQueue;
            foreach (var kvp in savedStates)
            {
                kvp.Value.CopyTo(kvp.Key.StoryState);
            }

            if (useRandomDeck)
            {
                Find.Storyteller.def = originalDef;
                Find.Storyteller.Notify_DefChanged();
            }

            list.Shuffle();
            return list;
        }
    }
}
