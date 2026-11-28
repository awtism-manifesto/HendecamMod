using System;
using HendecamMod.Common.Systems.CardGame;
using HendecamMod.Networking.Packets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Other
{
    public class CardDeckItem : ModItem
    {
        public override string Texture => "HendecamMod/Content/Items/Other/CardDeckItem";

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.useTime = 24;
            Item.useAnimation = 24;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noUseGraphic = true;
            Item.noMelee = true;
            Item.shoot = ModContent.ProjectileType<CardDeckProjectile>();
            Item.shootSpeed = 5.5f;
            Item.value = Item.buyPrice(silver: 50);
            Item.rare = ItemRarityID.Green;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            return player.ownedProjectileCounts[Item.shoot] <= 0;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Silk, 5)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }

    public class CardDeckProjectile : ModProjectile
    {
        public override string Texture => "HendecamMod/Content/Items/Other/CardDeckItem";

        public static float AuraRadius
        {
            get => CardGameManager.AuraRadiusPixels;
            set => CardGameManager.AuraRadiusPixels = value;
        }

        private static Asset<Texture2D> _perlinAsset;
        private static Texture2D _perlinAuraTex;

        private bool HostedTable
        {
            get => Projectile.ai[0] >= 1f;
            set => Projectile.ai[0] = value ? 1f : 0f;
        }

        private Vector2 AnchorCenter
        {
            get => new(Projectile.ai[1], Projectile.ai[2]);
            set
            {
                Projectile.ai[1] = value.X;
                Projectile.ai[2] = value.Y;
            }
        }

        private float _auraScale;
        private int _hostedTicks;
        private bool _localInAura;
        public readonly bool[] PlayersInAura = new bool[Main.maxPlayers];

        public override void SetDefaults()
        {
            Projectile.width = 28;
            Projectile.height = 28;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 3600;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        public override void Unload()
        {
            _perlinAsset = null;
            if (_perlinAuraTex != null)
            {
                Texture2D tex = _perlinAuraTex;
                _perlinAuraTex = null;
                Main.QueueMainThreadAction(() => tex.Dispose());
            }
        }

        public bool IsPlayerInAura(Player player)
        {
            if (!HostedTable || player == null || !player.active || player.dead)
                return false;

            float r = AuraRadius;
            return Vector2.DistanceSquared(player.Center, AnchorCenter) <= r * r;
        }

        public override void AI()
        {
            Projectile.rotation = 0f;

            if (!HostedTable)
            {
                Projectile.velocity *= 0.9f;

                if (Projectile.velocity.LengthSquared() < 0.2f)
                {
                    Projectile.velocity = Vector2.Zero;
                    AnchorCenter = Projectile.Center;
                    HostedTable = true;
                    _hostedTicks = 0;
                    Projectile.netUpdate = true;
                    TriggerHostSetup();
                }

                return;
            }

            _hostedTicks++;
            Projectile.velocity = Vector2.Zero;
            Projectile.Center = AnchorCenter + new Vector2(0f, MathF.Sin(Main.GameUpdateCount * 0.05f) * 4f);

            var mgr = CardGameManager.Instance;
            bool ownsOpenTable = mgr.TableIsOpen && mgr.HostPlayerWhoAmI == Projectile.owner;

            if (ownsOpenTable)
            {
                Projectile.timeLeft = 60;
            }
            else if (_hostedTicks > 45)
            {
                Projectile.Kill();
                return;
            }

            bool auraActive = ownsOpenTable && !mgr.GameInProgress;
            if (auraActive)
            {
                _auraScale = MathHelper.Lerp(_auraScale, 1f, 0.12f);
                UpdatePlayersInAura();
            }
            else
            {
                _auraScale = MathHelper.Lerp(_auraScale, 0f, 0.22f);
                if (_auraScale < 0.01f)
                    _auraScale = 0f;

                Array.Clear(PlayersInAura);
                _localInAura = false;
            }
        }

        private void TriggerHostSetup()
        {
            if (Projectile.owner == Main.myPlayer)
            {
                CardGameManager.Instance.RequestHostGameFromThrow(AnchorCenter);
                ModContent.GetInstance<CardGameUISystem>().OpenTableUI();
            }
        }

        private void UpdatePlayersInAura()
        {
            for (int i = 0; i < Main.maxPlayers; i++)
                PlayersInAura[i] = IsPlayerInAura(Main.player[i]);

            if (Main.dedServ)
                return;

            Player local = Main.LocalPlayer;
            bool inAuraNow = local.whoAmI >= 0 && local.whoAmI < Main.maxPlayers && PlayersInAura[local.whoAmI];

            if (!inAuraNow && CardGameManager.Instance.HasPendingInvite)
            {
                CardGameManager.Instance.HasPendingInvite = false;
                ModContent.GetInstance<CardGameUISystem>().CloseUI();
            }

            _localInAura = inAuraNow;
        }

        public override void OnKill(int timeLeft)
        {
            if (!Main.dedServ && CardGameManager.Instance.HasPendingInvite)
            {
                CardGameManager.Instance.HasPendingInvite = false;
                ModContent.GetInstance<CardGameUISystem>().CloseUI();
            }
        }

        private static Texture2D GetOrCreatePerlinAuraTexture()
        {
            if (_perlinAuraTex != null && !_perlinAuraTex.IsDisposed)
                return _perlinAuraTex;

            _perlinAsset ??= ModContent.Request<Texture2D>("Terraria/Images/Extra_193");
            if (!_perlinAsset.IsLoaded)
                return null;

            Texture2D srcTex = _perlinAsset.Value;
            int w = srcTex.Width;
            int h = srcTex.Height;

            Color[] src = new Color[w * h];
            srcTex.GetData(src);
            Color[] dst = new Color[w * h];

            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f - halfH) / halfH;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - halfW) / halfW;
                    float r = MathF.Sqrt(nx * nx + ny * ny);
                    int idx = y * w + x;

                    if (r >= 1f)
                    {
                        dst[idx] = Color.Transparent;
                        continue;
                    }

                    float noise = src[idx].R / 255f;
                    float inner = (1f - r * r) * (0.12f + 0.35f * noise);
                    float ring = MathF.Exp(-MathF.Pow((r - 0.91f) / 0.065f, 2f)) * (0.55f + 0.45f * noise);
                    float outerFade = MathHelper.Clamp((1f - r) / 0.05f, 0f, 1f);
                    float alpha = MathHelper.Clamp((inner + ring) * outerFade, 0f, 1f);

                    dst[idx] = new Color(alpha, alpha, alpha, alpha);
                }
            }

            _perlinAuraTex = new Texture2D(Main.graphics.GraphicsDevice, w, h);
            _perlinAuraTex.SetData(dst);
            return _perlinAuraTex;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (HostedTable && _auraScale > 0.01f)
            {
                Texture2D auraTex = GetOrCreatePerlinAuraTexture();
                if (auraTex != null)
                {
                    Vector2 auraPos = AnchorCenter - Main.screenPosition;
                    Vector2 auraOrigin = auraTex.Size() * 0.5f;
                    float targetScale = (AuraRadius * 2f / auraTex.Width) * _auraScale;
                    float time = Main.GlobalTimeWrappedHourly;

                    Color baseColor = _localInAura
                        ? new Color(110, 255, 175)
                        : new Color(255, 215, 110);

                    Main.spriteBatch.End();
                    Main.spriteBatch.Begin(
                        SpriteSortMode.Deferred,
                        BlendState.Additive,
                        Main.DefaultSamplerState,
                        DepthStencilState.None,
                        Main.Rasterizer,
                        null,
                        Main.GameViewMatrix.TransformationMatrix
                    );

                    Main.EntitySpriteDraw(auraTex, auraPos, null, baseColor * 0.65f, time * 0.35f, auraOrigin, targetScale, SpriteEffects.None, 0);
                    Main.EntitySpriteDraw(auraTex, auraPos, null, baseColor * 0.45f, -time * 0.22f, auraOrigin, targetScale * 0.98f, SpriteEffects.FlipHorizontally, 0);

                    Main.spriteBatch.End();
                    Main.spriteBatch.Begin(
                        SpriteSortMode.Deferred,
                        BlendState.AlphaBlend,
                        Main.DefaultSamplerState,
                        DepthStencilState.None,
                        Main.Rasterizer,
                        null,
                        Main.GameViewMatrix.TransformationMatrix
                    );
                }
            }

            Texture2D deckTex = TextureAssets.Projectile[Type].Value;
            Vector2 drawPos = Projectile.Center - Main.screenPosition;
            Vector2 origin = deckTex.Size() * 0.5f;

            Main.EntitySpriteDraw(deckTex, drawPos, null, lightColor, 0f, origin, Projectile.scale, SpriteEffects.None, 0);
            return false;
        }
    }
}