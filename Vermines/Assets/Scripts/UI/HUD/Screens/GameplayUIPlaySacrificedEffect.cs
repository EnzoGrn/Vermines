namespace Vermines.UI.Screen {

    /// <summary>
    /// Screen of PlaySacrificedPartisanEffect (Proles Caduca): lists the sacrificed partisans whose effect can be played.
    /// Same behaviour as the reborn screen (list of the graveyard, confirm popup that sends GameEvents.OnEffectSelectCard),
    /// its own GameObject in the scene so the texts can differ; the list comes from PlaySacrificedEffectPlugin.
    /// </summary>
    public class GameplayUIPlaySacrificedEffect : GameplayUIRebornEffect {}
}
