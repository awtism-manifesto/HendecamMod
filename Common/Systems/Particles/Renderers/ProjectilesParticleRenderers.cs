using Microsoft.Xna.Framework.Graphics;

namespace HendecamMod.Common.Systems.Particles.Renderers;

public class BeforeProjectilesParticleRendererLayered : ParticleRenderer
{
    public override void Load() => On_Main.DrawProjectiles += On_Main_DrawProjectiles;

    private void On_Main_DrawProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        DrawParticles();
        orig(self);
    }

    public override void DrawParticles()
    {
        Main.spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        for (int i = 0; i < ActiveParticleCount; i++)
            ParticleSystem.TypesByID[Particles[i].type].Draw(Particles[i]);
        Main.spriteBatch.End();
    }
}
public class BeforeProjectilesParticleRenderer : ParticleRenderer
{
    public override void Load() => On_Main.DrawProjectiles += On_Main_DrawProjectiles;

    private void On_Main_DrawProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        DrawParticles();
        orig(self);
    }
}

public class AfterProjectilesParticleRenderer : ParticleRenderer
{
    public override void Load() => On_Main.DrawProjectiles += On_Main_DrawProjectiles;

    private void On_Main_DrawProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        orig(self);
        DrawParticles();
    }
}
