namespace Kage
{
    /// <summary>
    /// The fight's stage sounds, read off its event stream (presentation only): a wave rolling in and one cleared on the road, the stage won or
    /// lost, a boss changing phase. Attached once per fight where the fight gets its <see cref="FightContext.Audio"/>.
    /// </summary>
    public static class FightSfx
    {
        public static void Attach(FightContext ctx)
        {
            if (ctx == null) return;
            ctx.Events.Published += e =>
            {
                var audio = ctx.Audio;
                if (audio == null) return;
                switch (e.Type)
                {
                    case CombatEventType.WaveStarted: audio.Play("hud_wave_start"); break;
                    case CombatEventType.WaveCleared: audio.Play("hud_wave_clear"); break;
                    case CombatEventType.StageCleared: audio.Play("hud_stage_clear"); break;
                    case CombatEventType.StageFailed: audio.Play("hud_stage_fail"); break;
                    case CombatEventType.FightLineSaid: StoryVoice.Say(e.SourceId, e.Name, e.MoveId); break;     // the foe's bark, voiced
                    case CombatEventType.BossPhaseChanged:
                        if (e.Index > 0) audio.Play("boss_phase_shift");
                        break;
                }
            };
        }
    }
}
