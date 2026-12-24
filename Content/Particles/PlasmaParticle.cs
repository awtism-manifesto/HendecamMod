using HendecamMod.Common.Systems.Particles;
using Microsoft.Xna.Framework.Graphics;

namespace HendecamMod.Content.Particles;

public class PlasmaParticle : ParticleType
{
    public override void OnSpawn(ref Particle particle)
    {
        particle.scale *= 2f;
        if (particle.data[0] <= 0f)
            particle.data[0] = 60f;

        particle.data[1] = particle.scale;
    }

    public override void Update(ref Particle particle)
    {
        particle.velocity *= 0.95f;

        float progress = 1f - particle.timer / particle.data[0];
        if (progress <= 0f)
        {
            particle.shouldDie = true;
            return;
        }

        particle.scale = particle.data[1] * progress;
    }

    public override void Draw(Particle particle)
    {
        Texture2D tex = Texture.Value;
        Vector2 pos = particle.position - Main.screenPosition;
        Vector2 origin = tex.Size() * 0.5f;

        Color color1 = particle.color;
        Vector3 hsl = Main.rgbToHsl(color1);

        float targetHue = hsl.X < 0.36f || hsl.X >= 0.92f ? 0.167f : hsl.X < 0.68f ? 0.5f : 0.833f;
        float hueDiff = targetHue - hsl.X;
        if (hueDiff > 0.5f)
            hueDiff -= 1f;
        else if (hueDiff < -0.5f)
            hueDiff += 1f;

        float midHue = (hsl.X + hueDiff * 0.72f + 1f) % 1f;
        float sameHueLift = MathHelper.Lerp(0.7f, 0.52f, MathF.Min(1f, MathF.Abs(hueDiff) * 8f));
        float midLight = hsl.Y < 0.08f
            ? MathHelper.Lerp(hsl.Z, 1f, 0.45f)
            : MathHelper.Clamp(MathF.Max(hsl.Z + 0.08f, sameHueLift), 0.52f, 0.72f);

        Color color2 = Main.hslToRgb(midHue, MathF.Min(1f, hsl.Y * 1.15f), midLight, color1.A);

        Main.spriteBatch.Draw(tex, pos, null, color1 * particle.opacity, particle.rotation, origin, particle.scale, SpriteEffects.None, 1f);
        Main.spriteBatch.Draw(tex, pos, null, color2 * particle.opacity, particle.rotation, origin, particle.scale * 0.8f, SpriteEffects.None, 0.5f);
        Main.spriteBatch.Draw(tex, pos, null, Color.White * particle.opacity, particle.rotation, origin, particle.scale * 0.6f, SpriteEffects.None, 0f);
    }
}