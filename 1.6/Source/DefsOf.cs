using RimWorld;
using Verse;

namespace ChesterChoose
{
    [DefOf]
    public static class DefsOf
    {
        public static StorytellerDef CC_ChesterChoose;
        public static StorytellerDef Randy;
        public static IncidentCategoryDef DiseaseAnimal;
        public static SoundDef CC_DealCard;
        public static SoundDef CC_FlipCard;
        public static SoundDef CC_RedrawCard;
        public static SoundDef CC_ChooseCard;

        static DefsOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DefsOf));
        }
    }
}
