using System;
using System.Collections.Generic;
using System.Linq;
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

        public static List<FiringIncident> GenerateBlindCards(int drawAmount, IIncidentTarget target = null)
        {
            var list = new List<FiringIncident>();
            FillFromRandomPool(list, drawAmount, target, CardPool.Any);
            EventViabilityUtility.PrimeCanFireNowCache(list);
            return list;
        }

        private static void FillFromRandomPool(List<FiringIncident> list, int drawAmount, IIncidentTarget target, CardPool pool)
        {
            target ??= Find.AnyPlayerHomeMap;
            if (target == null) return;

            var validDefs = new List<IncidentDef>();
            foreach (var def in DefDatabase<IncidentDef>.AllDefsListForReading)
            {
                if (def.hidden || !def.TargetAllowed(target) || def.IsBlacklisted()) continue;
                if (pool.Allows(def) is false) continue;
                var p = StorytellerUtility.DefaultParmsNow(def.category, target);
                if (def.Worker.CanFireNow(p))
                {
                    validDefs.Add(def);
                }
            }
        
            int attempts = 0;
            while (list.Count < drawAmount && attempts < 100 && validDefs.Any())
            {
                attempts++;
                if (!validDefs.TryRandomElementByWeight(d => Mathf.Max(0.01f, d.Worker.BaseChanceThisGame * d.Worker.ChanceFactorNow(target)), out var chosenDef))
                {
                    chosenDef = validDefs.RandomElement();
                }
        
                if (!ChesterChooseMod.settings.allowSameEventTwice && list.Any(i => i.def == chosenDef))
                {
                    validDefs.Remove(chosenDef);
                    continue;
                }
        
                var parms = StorytellerUtility.DefaultParmsNow(chosenDef.category, target);
                if (parms.points >= 0f) parms.points *= new FloatRange(0.5f, 1.5f).RandomInRange;

                var candidate = new FiringIncident(chosenDef, null, parms);
                if (!EventViabilityUtility.CanActuallyFire(candidate))
                {
                    continue;
                }

                list.Add(candidate);
            }
        }

        private static void SwitchStorytellerDef(StorytellerDef def)
        {
            Find.Storyteller.def = def;
            try
            {
                Find.Storyteller.Notify_DefChanged();
            }
            catch (Exception e)
            {
                Log.Error("[Chester Choose] a patch on Storyteller.Notify_DefChanged threw: " + e);
            }
        }

        public static List<FiringIncident> GenerateRedrawCards(int drawAmount, FiringIncident originalIncident = null, CardPool pool = CardPool.Any)
        {
            var list = new List<FiringIncident>();
            if (originalIncident != null)
            {
                list.Add(originalIncident);
            }

            var useRandomDeck = ChesterChooseMod.settings.randomDeck;
            var originalDef = Find.Storyteller.def;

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
            var ticksGameStart = Find.TickManager.TicksGame;

            try
            {
                if (useRandomDeck)
                {
                    SwitchStorytellerDef(DefsOf.Randy);
                }

                Find.Storyteller.incidentQueue = new IncidentQueue();
                var safetyLimit = 5000;

                while (list.Count < drawAmount && safetyLimit > 0)
                {
                    safetyLimit--;
                    Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + 1000);
                    foreach (var fi in Find.Storyteller.MakeIncidentsForInterval())
                    {
                        if (fi.IsBlacklisted())
                        {
                            continue;
                        }
                        if (pool.Allows(fi.def) is false)
                        {
                            continue;
                        }
                        if (!ChesterChooseMod.settings.allowSameEventTwice && list.Any(i => i.def == fi.def))
                        {
                            continue;
                        }
                        list.Add(fi);
                        if (list.Count >= drawAmount)
                        {
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("[Chester Choose] card generation threw, restoring game state: " + e);
            }
            finally
            {
                Find.TickManager.DebugSetTicksGame(ticksGameStart);
                Find.Storyteller.incidentQueue = originalQueue;
                foreach (var kvp in savedStates)
                {
                    kvp.Value.CopyTo(kvp.Key.StoryState);
                }
                if (useRandomDeck && Find.Storyteller.def != originalDef)
                {
                    SwitchStorytellerDef(originalDef);
                }
            }

            list.RemoveAll(fi => !EventViabilityUtility.CanActuallyFire(fi));

            if (list.Count < drawAmount)
            {
                FillFromRandomPool(list, drawAmount, originalIncident?.parms?.target ?? Find.AnyPlayerHomeMap, pool);
            }

            list.Shuffle();
            EventViabilityUtility.PrimeCanFireNowCache(list);
            return list;
        }
    }
}
