using HendecamMod.Common.Systems.Particles;
using Microsoft.Xna.Framework.Graphics;

namespace HendecamMod.Content.Particles;

public class FlameParticle : ParticleType
{
    public override void OnSpawn(ref Particle particle)
    {
        if (particle.data[0] <= 0f)
            particle.data[0] = 30f;

        particle.scale *= Main.rand.NextFloat(1f, 1.2f);
        particle.data[1] = particle.scale;

        if (particle.velocity != Vector2.Zero)
            particle.rotation = particle.velocity.ToRotation() + MathHelper.PiOver2;
    }

    public override void Update(ref Particle particle)
    {
        float maxTime = particle.data[0];
        float timeLeft = maxTime - particle.timer;

        if (timeLeft <= 0f || particle.scale <= 0f)
        {
            Kill(ref particle);
            return;
        }

        if (particle.data[2] != 0f)
            particle.rotation += particle.data[2];
        else if (particle.velocity != Vector2.Zero)
            particle.rotation = particle.velocity.ToRotation() + MathHelper.PiOver2;

        particle.scale = particle.data[1] * (timeLeft / (maxTime + 1f));
    }

    public override void Draw(Particle particle)
    {
        Texture2D texture = Texture.Value;
        Vector2 origin = texture.Size() * 0.5f;
        Color drawColor = particle.color * (75f / 255f) * particle.opacity;
        drawColor.A = 0;

        for (int i = 0; i < 5; i++)
        {
            Vector2 drawPos = particle.position - Main.screenPosition + Main.rand.NextVector2Square(-2f, 2f) * particle.scale;
            Main.spriteBatch.Draw(texture, drawPos, null, drawColor, particle.rotation, origin, particle.scale, SpriteEffects.None, 0f);
        }
    }
}