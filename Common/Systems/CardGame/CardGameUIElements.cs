using System;
using System.Collections.Generic;
using HendecamMod.Networking.Packets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.UI.Chat;

namespace HendecamMod.Common.Systems.CardGame
{
    public static class UIFittedText
    {
        public static void Draw(SpriteBatch sb, string text, Vector2 pos, float maxWidth, float maxScale, Color color, bool center = false)
        {
            if (string.IsNullOrEmpty(text))
                return;

            DynamicSpriteFont font = FontAssets.MouseText.Value;
            Vector2 size = ChatManager.GetStringSize(font, text, Vector2.One);
            if (size.X <= 0f)
                return;

            float scale = maxScale;
            if (size.X * scale > maxWidth && maxWidth > 10f)
                scale = maxWidth / size.X;

            Vector2 drawPos = center ? new Vector2(pos.X - (size.X * scale * 0.5f), pos.Y) : pos;
            ChatManager.DrawColorCodedStringWithShadow(sb, font, text, drawPos, color, 0f, Vector2.Zero, new Vector2(scale));
        }

        public static void DrawWrapped(SpriteBatch sb, string text, Rectangle bounds, float maxScale, Color color, int maxLines = 2)
        {
            if (string.IsNullOrEmpty(text))
                return;

            DynamicSpriteFont font = FontAssets.MouseText.Value;
            float maxWidth = Math.Max(20f, bounds.Width);
            Vector2 singleSize = ChatManager.GetStringSize(font, text, Vector2.One);

            if (singleSize.X * maxScale <= maxWidth)
            {
                float y = bounds.Y + (bounds.Height - singleSize.Y * maxScale) * 0.5f + 2f;
                ChatManager.DrawColorCodedStringWithShadow(sb, font, text, new Vector2(bounds.X, y), color, 0f, Vector2.Zero, new Vector2(maxScale));
                return;
            }

            string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            List<string> lines = new List<string>(maxLines);
            string current = "";

            for (int i = 0; i < words.Length; i++)
            {
                string candidate = string.IsNullOrEmpty(current) ? words[i] : $"{current} {words[i]}";
                if (lines.Count < maxLines - 1 && ChatManager.GetStringSize(font, candidate, Vector2.One).X * maxScale > maxWidth && !string.IsNullOrEmpty(current))
                {
                    lines.Add(current);
                    current = words[i];
                }
                else
                {
                    current = candidate;
                }
            }

            if (!string.IsNullOrEmpty(current))
                lines.Add(current);

            float scale = maxScale;
            float widest = 0f;
            for (int i = 0; i < lines.Count; i++)
                widest = Math.Max(widest, ChatManager.GetStringSize(font, lines[i], Vector2.One).X);

            if (widest * scale > maxWidth)
                scale = maxWidth / widest;

            float lineHeight = font.LineSpacing * scale * 0.92f;
            float totalHeight = lines.Count * lineHeight + 4f;
            if (totalHeight > bounds.Height)
            {
                scale *= bounds.Height / totalHeight;
                lineHeight = font.LineSpacing * scale * 0.92f;
                totalHeight = lines.Count * lineHeight + 4f;
            }

            float startY = bounds.Y + MathF.Max(0f, (bounds.Height - totalHeight) * 0.5f);
            for (int i = 0; i < lines.Count; i++)
            {
                ChatManager.DrawColorCodedStringWithShadow(
                    sb,
                    font,
                    lines[i],
                    new Vector2(bounds.X, startY + i * lineHeight),
                    color,
                    0f,
                    Vector2.Zero,
                    new Vector2(scale));
            }
        }
    }

    public class ResponsiveButton : UIPanel
    {
        private string _text;
        private readonly float _maxScale;
        private readonly Action _onPress;
        private readonly Action _onRightPress;
        private float _anchorLeft;
        private int _flashTimer;
        private int _shakeTimer;

        public bool IsDisabled;
        public bool GlowWhenAlert;
        public Color BaseColor = new Color(45, 75, 115, 240);
        public Color BaseBorderColor = new Color(20, 30, 45);
        public Color HoverColor = new Color(75, 115, 170, 255);
        public Color PressColor = new Color(110, 165, 220, 255);
        public Color ErrorColor = new Color(200, 45, 45, 255);
        public Color TextColor = Color.White;

        public ResponsiveButton(string text, float textScale, Action onPress, Action onRightPress = null)
        {
            _text = text;
            _maxScale = textScale;
            _onPress = onPress;
            _onRightPress = onRightPress;
            SetPadding(0f);
            BackgroundColor = BaseColor;
            BorderColor = BaseBorderColor;
        }

        public void SetBounds(float left, float top, float width, float height)
        {
            _anchorLeft = left;
            Left.Set(left, 0f);
            Top.Set(top, 0f);
            Width.Set(width, 0f);
            Height.Set(height, 0f);
        }

        public void SetX(float left)
        {
            _anchorLeft = left;
            if (_shakeTimer <= 0)
                Left.Set(left, 0f);
        }

        public void SetText(string text) => _text = text ?? "";

        public void TriggerShake()
        {
            _shakeTimer = 22;
            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            if (IsDisabled)
                return;

            _flashTimer = 8;
            SoundEngine.PlaySound(SoundID.MenuTick);
            _onPress?.Invoke();
        }

        public override void RightMouseDown(UIMouseEvent evt)
        {
            base.RightMouseDown(evt);
            if (IsDisabled)
                return;

            if (_onRightPress != null)
            {
                _flashTimer = 8;
                SoundEngine.PlaySound(SoundID.MenuTick);
                _onRightPress.Invoke();
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;

            if (_shakeTimer > 0)
            {
                _shakeTimer--;
                float offset = _shakeTimer > 0 ? MathF.Sin(_shakeTimer * 2.1f) * 7f : 0f;
                Left.Set(_anchorLeft + offset, 0f);
                BackgroundColor = ErrorColor;
                BorderColor = Color.Red;
                Recalculate();
                return;
            }

            if (Left.Pixels != _anchorLeft)
            {
                Left.Set(_anchorLeft, 0f);
                Recalculate();
            }

            if (IsDisabled)
            {
                BackgroundColor = BaseColor * 0.55f;
                BorderColor = BaseBorderColor * 0.65f;
            }
            else if (_flashTimer > 0)
            {
                _flashTimer--;
                BackgroundColor = PressColor;
                BorderColor = Color.Gold;
            }
            else if (GlowWhenAlert)
            {
                float pulse = 0.5f + 0.5f * MathF.Sin((float)Main.timeForVisualEffects * 0.14f);
                BackgroundColor = Color.Lerp(new Color(145, 90, 15, 245), new Color(225, 160, 30, 255), pulse);
                BorderColor = Color.Lerp(Color.Gold, Color.White, pulse);
            }
            else if (IsMouseHovering)
            {
                BackgroundColor = HoverColor;
                BorderColor = Color.Yellow;
            }
            else
            {
                BackgroundColor = BaseColor;
                BorderColor = BaseBorderColor;
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (string.IsNullOrEmpty(_text))
                return;

            CalculatedStyle dim = GetDimensions();
            string[] lines = _text.Split('\n');
            float lineStep = 18f;
            float totalH = lines.Length * lineStep;
            float startY = dim.Y + (dim.Height - totalH) * 0.5f + 2f;
            Color drawColor = IsDisabled ? TextColor * 0.45f : TextColor;

            for (int i = 0; i < lines.Length; i++)
            {
                UIFittedText.Draw(
                    spriteBatch,
                    lines[i],
                    new Vector2(dim.X + dim.Width * 0.5f, startY + i * lineStep),
                    dim.Width - 12f,
                    _maxScale,
                    drawColor,
                    center: true);
            }
        }
    }

    public class UISeatElement : UIPanel
    {
        private struct SeatParticle
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public Color Color;
            public float Scale;
            public float Rotation;
            public int Life;
            public int MaxLife;
            public bool IsBadSmoke;
        }

        private readonly int _seatIndex;
        private readonly Action _onClick;
        private readonly List<SeatParticle> _particles = new List<SeatParticle>();
        private int _lastFinishRank;
        private float _animTick;

        public UISeatElement(int seatIndex, Action onClick)
        {
            _seatIndex = seatIndex;
            _onClick = onClick;
            SetPadding(0f);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            _onClick?.Invoke();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;

            _animTick += 0.06f;
            var mgr = CardGameManager.Instance;
            ModeTheme theme = ModeTheme.ForMode(mgr.CurrentMode);
            SeatInfo seat = mgr.Seats[_seatIndex];
            int rank = seat.HasForfeited ? 4 : seat.FinishRank;
            bool isActiveTurn = mgr.GameInProgress && mgr.CurrentTurnSeat == _seatIndex && rank == 0;

            if (rank != _lastFinishRank)
            {
                if (rank == 1 || rank == 2)
                {
                    int burstCount = rank == 1 ? 26 : 16;
                    Color burstColor = rank == 1 ? new Color(255, 225, 75) : new Color(135, 235, 255);
                    for (int i = 0; i < burstCount; i++)
                    {
                        float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                        float speed = Main.rand.NextFloat(1.2f, 4.2f);
                        _particles.Add(new SeatParticle
                        {
                            Pos = new Vector2(Width.Pixels * 0.5f + Main.rand.NextFloat(-40f, 40f), 46f + Main.rand.NextFloat(-16f, 16f)),
                            Vel = angle.ToRotationVector2() * speed,
                            Color = Color.Lerp(burstColor, Color.White, Main.rand.NextFloat(0f, 0.45f)),
                            Scale = Main.rand.NextFloat(0.35f, 0.75f),
                            Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                            Life = 0,
                            MaxLife = Main.rand.Next(28, 52),
                            IsBadSmoke = false
                        });
                    }
                    SoundEngine.PlaySound(rank == 1 ? SoundID.ResearchComplete : SoundID.Item4);
                }
                else if (rank == 3 || rank == 4)
                {
                    int burstCount = rank == 4 ? 22 : 14;
                    Color badColor = rank == 4 ? new Color(110, 25, 25) : new Color(115, 75, 35);
                    for (int i = 0; i < burstCount; i++)
                    {
                        _particles.Add(new SeatParticle
                        {
                            Pos = new Vector2(Main.rand.NextFloat(16f, Width.Pixels - 16f), Main.rand.NextFloat(10f, 40f)),
                            Vel = new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(0.6f, 2.2f)),
                            Color = badColor,
                            Scale = Main.rand.NextFloat(0.35f, 0.65f),
                            Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                            Life = 0,
                            MaxLife = Main.rand.Next(30, 55),
                            IsBadSmoke = true
                        });
                    }
                    SoundEngine.PlaySound(rank == 4 ? SoundID.NPCDeath1 : SoundID.Item16);
                }
                _lastFinishRank = rank;
            }

            if (isActiveTurn && Main.rand.NextBool(8))
            {
                _particles.Add(new SeatParticle
                {
                    Pos = new Vector2(Main.rand.NextFloat(10f, Width.Pixels - 10f), Main.rand.NextFloat(8f, Height.Pixels - 10f)),
                    Vel = new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), Main.rand.NextFloat(-0.85f, -0.35f)),
                    Color = new Color(255, 235, 110),
                    Scale = Main.rand.NextFloat(0.24f, 0.44f),
                    Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                    Life = 0,
                    MaxLife = Main.rand.Next(20, 34),
                    IsBadSmoke = false
                });
            }
            else if ((rank == 1 || rank == 2) && Main.rand.NextBool(rank == 1 ? 5 : 9))
            {
                Color c = rank == 1 ? new Color(255, 225, 75) : new Color(135, 235, 255);
                _particles.Add(new SeatParticle
                {
                    Pos = new Vector2(Main.rand.NextFloat(12f, Width.Pixels - 12f), Main.rand.NextFloat(10f, Height.Pixels - 12f)),
                    Vel = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), Main.rand.NextFloat(-0.9f, -0.3f)),
                    Color = c,
                    Scale = Main.rand.NextFloat(0.28f, rank == 1 ? 0.58f : 0.42f),
                    Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                    Life = 0,
                    MaxLife = Main.rand.Next(24, 42),
                    IsBadSmoke = false
                });
            }
            else if ((rank == 3 || rank == 4) && Main.rand.NextBool(rank == 4 ? 6 : 10))
            {
                Color badColor = rank == 4 ? new Color(120, 30, 30) : new Color(115, 80, 40);
                _particles.Add(new SeatParticle
                {
                    Pos = new Vector2(Main.rand.NextFloat(14f, Width.Pixels - 14f), Main.rand.NextFloat(8f, 28f)),
                    Vel = new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), Main.rand.NextFloat(0.5f, 1.3f)),
                    Color = badColor,
                    Scale = Main.rand.NextFloat(0.28f, 0.5f),
                    Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                    Life = 0,
                    MaxLife = Main.rand.Next(26, 46),
                    IsBadSmoke = true
                });
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Pos += p.Vel;
                p.Vel *= 0.96f;
                p.Rotation += p.IsBadSmoke ? -0.05f : 0.08f;
                p.Life++;
                if (p.Life >= p.MaxLife)
                    _particles.RemoveAt(i);
                else
                    _particles[i] = p;
            }

            float pulse = 0.5f + 0.5f * MathF.Sin((float)Main.timeForVisualEffects * 0.11f);
            if (rank == 1)
            {
                BackgroundColor = Color.Lerp(new Color(125, 95, 18, 245), new Color(165, 128, 28, 250), pulse);
                BorderColor = IsMouseHovering ? Color.Yellow : Color.Lerp(Color.Gold, Color.LightYellow, pulse);
            }
            else if (rank == 2)
            {
                BackgroundColor = Color.Lerp(new Color(38, 85, 130, 245), new Color(55, 110, 165, 250), pulse);
                BorderColor = IsMouseHovering ? Color.Yellow : new Color(140, 235, 255);
            }
            else if (rank == 3)
            {
                BackgroundColor = new Color(75, 50, 28, 240);
                BorderColor = IsMouseHovering ? Color.Yellow : new Color(150, 95, 45);
            }
            else if (rank == 4)
            {
                BackgroundColor = new Color(68, 22, 26, 240);
                BorderColor = IsMouseHovering ? Color.Yellow : new Color(185, 45, 50);
            }
            else if (isActiveTurn)
            {
                bool isLocalSeat = _seatIndex == mgr.GetLocalControlledSeat();
                Color c1 = isLocalSeat ? new Color(36, 132, 68, 252) : new Color(46, 116, 86, 248);
                Color c2 = isLocalSeat ? new Color(58, 178, 96, 255) : new Color(70, 152, 114, 255);
                BackgroundColor = Color.Lerp(c1, c2, pulse);
                BorderColor = Color.Lerp(Color.Gold, Color.White, pulse * 0.7f);
            }
            else if (mgr.GameInProgress)
            {
                BackgroundColor = new Color((int)(theme.SeatBg.R * 0.62f), (int)(theme.SeatBg.G * 0.62f), (int)(theme.SeatBg.B * 0.62f), 205);
                BorderColor = new Color(18, 22, 30, 210);
            }
            else
            {
                BackgroundColor = IsMouseHovering ? theme.SeatHoverBg : theme.SeatBg;
                BorderColor = IsMouseHovering ? Color.Yellow : new Color(20, 30, 45);
            }
        }

        private static void DrawTurnGlowFrame(SpriteBatch spriteBatch, CalculatedStyle dim, float pulse)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Color gold = Color.Lerp(new Color(255, 200, 40), new Color(255, 248, 165), pulse);
            Color outerGlow = gold * (0.28f + 0.22f * pulse);

            int x = (int)dim.X;
            int y = (int)dim.Y;
            int w = (int)dim.Width;
            int h = (int)dim.Height;

            spriteBatch.Draw(pixel, new Rectangle(x - 4, y - 4, w + 8, 4), outerGlow);
            spriteBatch.Draw(pixel, new Rectangle(x - 4, y + h, w + 8, 4), outerGlow);
            spriteBatch.Draw(pixel, new Rectangle(x - 4, y, 4, h), outerGlow);
            spriteBatch.Draw(pixel, new Rectangle(x + w, y, 4, h), outerGlow);

            spriteBatch.Draw(pixel, new Rectangle(x, y, w, 5), gold);
            spriteBatch.Draw(pixel, new Rectangle(x, y + h - 3, w, 3), gold);
            spriteBatch.Draw(pixel, new Rectangle(x, y, 3, h), gold);
            spriteBatch.Draw(pixel, new Rectangle(x + w - 3, y, 3, h), gold);

            int bob = (int)MathF.Round(MathF.Sin((float)Main.timeForVisualEffects * 0.16f) * 3f);
            int arrowCy = y + 20;
            for (int row = -5; row <= 5; row++)
            {
                int span = 6 - Math.Abs(row);
                spriteBatch.Draw(pixel, new Rectangle(x + 9 + bob, arrowCy + row, span, 1), gold);
                spriteBatch.Draw(pixel, new Rectangle(x + w - 9 - bob - span, arrowCy + row, span, 1), gold);
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            CalculatedStyle dim = GetDimensions();
            var mgr = CardGameManager.Instance;
            SeatInfo s = mgr.Seats[_seatIndex];
            int rank = s.HasForfeited ? 4 : s.FinishRank;
            bool isActiveTurn = mgr.GameInProgress && mgr.CurrentTurnSeat == _seatIndex && rank == 0;
            bool isDimmed = mgr.GameInProgress && !isActiveTurn && rank == 0;
            bool canHostConfigure = mgr.IsLocalPlayerHost() && !mgr.GameInProgress;

            if (isActiveTurn)
            {
                float pulse = 0.5f + 0.5f * MathF.Sin((float)Main.timeForVisualEffects * 0.11f);
                DrawTurnGlowFrame(spriteBatch, dim, pulse);
            }

            Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tearTex.Size() * 0.5f;

            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];
                float progress = (float)p.Life / p.MaxLife;
                float alpha = MathF.Sin(progress * MathHelper.Pi);
                Vector2 drawPos = new Vector2(dim.X, dim.Y) + p.Pos;

                if (p.IsBadSmoke)
                {
                    Color darkCol = p.Color * (alpha * 0.85f);
                    spriteBatch.Draw(tearTex, drawPos, null, darkCol, p.Rotation, tearOrigin, new Vector2(p.Scale * 0.7f, p.Scale * 0.7f), SpriteEffects.None, 0f);
                }
                else
                {
                    Color glowCol = p.Color with { A = 0 } * alpha;
                    spriteBatch.Draw(tearTex, drawPos, null, glowCol, p.Rotation, tearOrigin, new Vector2(p.Scale * 0.45f, p.Scale), SpriteEffects.None, 0f);
                    spriteBatch.Draw(tearTex, drawPos, null, glowCol, p.Rotation + MathHelper.PiOver2, tearOrigin, new Vector2(p.Scale * 0.45f, p.Scale), SpriteEffects.None, 0f);
                }
            }

            if (rank >= 1 && rank <= 4)
            {
                Vector2 badgePos = new Vector2(dim.X + dim.Width - 22f, dim.Y + 20f + MathF.Sin(_animTick * 2f) * 2.5f);
                int iconItemId = rank switch
                {
                    1 => ItemID.GoldCrown,
                    2 => ItemID.PlatinumCrown,
                    3 => ItemID.PoopBlock,
                    _ => ItemID.Skull
                };
                Main.instance.LoadItem(iconItemId);
                Texture2D iconTex = TextureAssets.Item[iconItemId].Value;
                spriteBatch.Draw(iconTex, badgePos, null, Color.White, MathF.Sin(_animTick) * 0.1f, iconTex.Size() * 0.5f, 0.88f, SpriteEffects.None, 0f);
            }

            string nameLine = s.GetDisplayName(_seatIndex);

            string midLine = "";
            if (s.Type != SeatType.Closed || s.HasForfeited)
            {
                if (mgr.CurrentMode == CardGameMode.TexasHoldEm)
                {
                    string extra = s.CurrentStreetBetCopper > 0
                        ? CardGameLang.Get("Seats.BetSuffix", CardGameLang.FormatCoins(s.CurrentStreetBetCopper))
                        : "";
                    string cardsPart = CardGameLang.Get("Seats.CardsCount", s.Hand.Count, extra);
                    string stackText = s.Type == SeatType.House ? "INF" : CardGameLang.FormatCoins(s.StackCopper);
                    midLine = CardGameLang.Get("Seats.StackLine", stackText, cardsPart);
                }
                else if (mgr.CurrentMode == CardGameMode.Uno)
                {
                    string unoTag = s.CalledUno ? CardGameLang.Get("Seats.UnoCalledSuffix") : "";
                    midLine = CardGameLang.Get("Seats.CardsCount", s.Hand.Count, unoTag);
                }
                else
                {
                    string passText = s.HasPassed && !s.HasForfeited ? CardGameLang.Get("Seats.PassedSuffix") : "";
                    midLine = CardGameLang.Get("Seats.CardsCount", s.Hand.Count, passText);
                }
            }
            else if (canHostConfigure && _seatIndex > 0)
            {
                midLine = CardGameLang.Get("Seats.ClickToChange");
            }

            string rawBadge = s.GetTitleBadge(mgr.CurrentMode);
            Color badgeColor = rank switch
            {
                1 => new Color(255, 232, 85),
                2 => new Color(140, 240, 255),
                3 => new Color(215, 145, 85),
                4 => new Color(255, 90, 90),
                _ => Color.Gold
            };

            float centerX = dim.X + dim.Width * 0.5f;
            float maxTextW = dim.Width - (isActiveTurn ? 46f : 18f);
            Color nameColor = isActiveTurn ? new Color(255, 250, 175) : (isDimmed ? Color.White * 0.65f : Color.White);
            Color midColor = s.CalledUno ? Color.Gold : (isDimmed ? Color.LightGray * 0.65f : Color.LightGray);

            UIFittedText.Draw(spriteBatch, nameLine, new Vector2(centerX, dim.Y + 10f), maxTextW, isActiveTurn ? 0.92f : 0.85f, nameColor, center: true);
            if (!string.IsNullOrEmpty(midLine))
                UIFittedText.Draw(spriteBatch, midLine, new Vector2(centerX, dim.Y + 34f), dim.Width - 18f, 0.78f, midColor, center: true);

            if (mgr.CurrentMode == CardGameMode.Uno && s.Type != SeatType.Closed && s.Hand.Count > 0)
            {
                DrawMiniUnoHandFan(spriteBatch, dim, s.Hand.Count, isDimmed ? 0.68f : 1f);
                if (!string.IsNullOrEmpty(rawBadge))
                    UIFittedText.Draw(spriteBatch, rawBadge, new Vector2(centerX, dim.Y + 96f), dim.Width - 18f, 0.8f, badgeColor, center: true);
            }
            else if (!string.IsNullOrEmpty(rawBadge))
            {
                UIFittedText.Draw(spriteBatch, rawBadge, new Vector2(centerX, dim.Y + 64f), dim.Width - 18f, 1.02f, badgeColor, center: true);
            }
        }

        private static void DrawMiniUnoHandFan(SpriteBatch spriteBatch, CalculatedStyle dim, int cardCount, float brightness)
        {
            int visibleIcons = Math.Min(cardCount, 12);
            float iconW = 28f;
            float iconH = 38f;
            float step = visibleIcons <= 1 ? 0f : Math.Min(16f, (dim.Width - 36f - iconW) / (visibleIcons - 1));
            float totalW = iconW + (visibleIcons - 1) * step;
            float startX = dim.X + (dim.Width - totalW) * 0.5f;
            float topY = dim.Y + 58f;

            string backPath = UICardElement.GetActiveBackPath();
            bool hasUnoBack = ModContent.HasAsset(backPath);
            Texture2D tex = hasUnoBack
                ? ModContent.Request<Texture2D>(backPath, AssetRequestMode.ImmediateLoad).Value
                : TextureAssets.MagicPixel.Value;

            Color tint = Color.White * brightness;
            for (int i = 0; i < visibleIcons; i++)
            {
                Rectangle r = new Rectangle((int)(startX + i * step), (int)topY, (int)iconW, (int)iconH);
                if (hasUnoBack)
                {
                    spriteBatch.Draw(tex, r, tint);
                }
                else
                {
                    spriteBatch.Draw(tex, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Color.Gold * brightness);
                    spriteBatch.Draw(tex, r, new Color(30, 30, 35) * brightness);
                }
            }
        }
    }

    public class UIStatusBox : UIPanel
    {
        public string Text = "";
        public Color AccentColor = Color.Gold;

        public UIStatusBox()
        {
            BackgroundColor = new Color(14, 32, 23, 235);
            SetPadding(0f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dim = GetDimensions();

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            spriteBatch.Draw(pixel, new Rectangle((int)dim.X + 2, (int)dim.Y + 3, 5, (int)dim.Height - 6), AccentColor);

            string cleanText = Text ?? "";
            int turnIdx = cleanText.IndexOf(" | TURN:", StringComparison.Ordinal);
            if (turnIdx >= 0)
                cleanText = cleanText.Substring(0, turnIdx);

            Rectangle textBounds = new Rectangle(
                (int)dim.X + 18,
                (int)dim.Y + 6,
                (int)dim.Width - 32,
                (int)dim.Height - 12);

            UIFittedText.DrawWrapped(spriteBatch, cleanText, textBounds, 1.14f, Color.Gold, maxLines: 2);
        }
    }

    public class UICardElement : UIElement
    {
        public PlayingCard Card;
        public bool IsSelected;
        public bool Interactive;
        private readonly Action<UICardElement> _onCardPressed;

        private Vector2 _currentDrawOffset;
        private float _currentLift;
        private float _currentRotation;
        private float _currentScale;
        private float _baseScale;

        public const string SheetPath = "HendecamMod/Assets/Textures/Misc/CardDeck";
        public const string BackPath = "HendecamMod/Assets/Textures/Misc/CardBack";
        public const string UnoSheetPath = "HendecamMod/Assets/Textures/Misc/UnoDeck";
        public const string UnoOverlayPath = "HendecamMod/Assets/Textures/Misc/UnoDeckOverlay";
        public const string UnoBackPath = "HendecamMod/Assets/Textures/Misc/UnoBack";
        public const string UnoMercySheetPath = "HendecamMod/Assets/Textures/Misc/UnoDeck_Mercy";
        public const string UnoMercyBackPath = "HendecamMod/Assets/Textures/Misc/UnoBack_Mercy";

        private const int UnoMercyTotalFrames = 21;
        private static readonly Dictionary<UnoColor, Texture2D> _mercyBaseTextures = new Dictionary<UnoColor, Texture2D>();

        public static string GetActiveBackPath()
        {
            var mgr = CardGameManager.Instance;
            if (mgr.CurrentMode == CardGameMode.Uno)
                return mgr.IsUnoMercy ? UnoMercyBackPath : UnoBackPath;

            return BackPath;
        }

        public static void UnloadTextures()
        {
            if (_mercyBaseTextures.Count == 0)
                return;

            var toDispose = new List<Texture2D>(_mercyBaseTextures.Values);
            _mercyBaseTextures.Clear();
            Main.QueueMainThreadAction(() =>
            {
                foreach (var tex in toDispose)
                {
                    if (tex != null && !tex.IsDisposed)
                        tex.Dispose();
                }
            });
        }

        private static void GetMercyPalette(UnoColor color, out Color deep, out Color mid, out Color bright)
        {
            switch (color)
            {
                case UnoColor.Red:
                    deep = new Color(110, 12, 18);
                    mid = new Color(182, 24, 30);
                    bright = new Color(230, 56, 48);
                    break;
                case UnoColor.Yellow:
                    deep = new Color(142, 92, 6);
                    mid = new Color(208, 154, 14);
                    bright = new Color(246, 206, 46);
                    break;
                case UnoColor.Green:
                    deep = new Color(12, 76, 30);
                    mid = new Color(26, 138, 54);
                    bright = new Color(62, 188, 86);
                    break;
                case UnoColor.Blue:
                    deep = new Color(10, 48, 118);
                    mid = new Color(20, 96, 194);
                    bright = new Color(58, 152, 238);
                    break;
                default:
                    deep = new Color(36, 36, 42);
                    mid = new Color(64, 64, 72);
                    bright = new Color(96, 96, 108);
                    break;
            }
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private static Texture2D GetOrCreateMercyBaseTexture(Texture2D mercySheet, UnoColor color)
        {
            if (_mercyBaseTextures.TryGetValue(color, out Texture2D cached) && cached != null && !cached.IsDisposed)
                return cached;

            int frameW = mercySheet.Width;
            int frameH = mercySheet.Height / UnoMercyTotalFrames;
            if (frameW <= 0 || frameH <= 0)
                return null;

            Color[] src = new Color[frameW * frameH];
            mercySheet.GetData(0, new Rectangle(0, 0, frameW, frameH), src, 0, src.Length);
            Color[] dst = new Color[src.Length];

            GetMercyPalette(color, out Color deepCol, out Color midCol, out Color brightCol);

            float halfW = frameW * 0.5f;
            float halfH = frameH * 0.5f;
            int seed = (int)color * 97 + 13;

            for (int y = 0; y < frameH; y++)
            {
                float ny = (y + 0.5f - halfH) / halfH;
                for (int x = 0; x < frameW; x++)
                {
                    int idx = y * frameW + x;
                    Color px = src[idx];
                    if (px.A == 0)
                    {
                        dst[idx] = Color.Transparent;
                        continue;
                    }

                    // Keep the black border and black tilted oval outline untinted
                    float lum = (px.R + px.G + px.B) / (3f * 255f);
                    if (lum < 0.22f)
                    {
                        dst[idx] = px;
                        continue;
                    }

                    // Approximate the tilted No Mercy oval coordinate space (~30 deg tilt)
                    float rx = nx_rot(x, halfW, ny, 0.866f, -0.5f);
                    float ry = ny_rot(x, halfW, ny, 0.5f, 0.866f);
                    float ovalDist = MathF.Sqrt((rx / 0.62f) * (rx / 0.62f) + (ry / 0.94f) * (ry / 0.94f));
                    bool insideOval = ovalDist < 1.0f;

                    float nx = (x + 0.5f - halfW) / halfW;
                    // Diagonal satin sweep across the card (brighter upper-center/right, deeper lower-left & corners)
                    float diagSweep = MathHelper.Clamp(0.52f + nx * 0.24f - ny * 0.42f, 0f, 1f);
                    float sheenBand = MathF.Exp(-MathF.Pow((rx * 0.85f + ry * 0.45f + 0.12f) / 0.46f, 2f));

                    Color shaded;
                    if (insideOval)
                    {
                        float centerLift = MathHelper.Clamp(1f - ovalDist * 0.42f, 0f, 1f);
                        float t = MathHelper.Clamp(diagSweep * 0.6f + sheenBand * 0.35f + centerLift * 0.22f, 0f, 1f);
                        shaded = t < 0.5f
                            ? Color.Lerp(deepCol, midCol, t * 2f)
                            : Color.Lerp(midCol, brightCol, (t - 0.5f) * 2f);
                    }
                    else
                    {
                        float edgeDarken = MathHelper.Clamp((ovalDist - 0.95f) * 0.85f, 0f, 1f);
                        float t = MathHelper.Clamp(diagSweep * 0.55f - edgeDarken * 0.45f, 0f, 1f);
                        shaded = Color.Lerp(deepCol, midCol, t);
                    }

                    // Subtle real-life distressed grunge specks and fine diagonal scuff lines
                    float nSpeck = Hash01(x, y, seed);
                    float nStreak = Hash01((x + y) / 2, y - x / 3, seed + 5);
                    if (nSpeck > 0.965f)
                        shaded = Color.Lerp(shaded, Color.White, 0.28f);
                    else if (nStreak > 0.95f && MathF.Abs(nx) > 0.35f)
                        shaded = Color.Lerp(shaded, Color.White, 0.16f);
                    else if (nSpeck < 0.055f)
                        shaded = Color.Lerp(shaded, Color.Black, 0.14f);

                    shaded.A = px.A;
                    dst[idx] = shaded;
                }
            }

            Texture2D generated = new Texture2D(Main.graphics.GraphicsDevice, frameW, frameH);
            generated.SetData(dst);
            _mercyBaseTextures[color] = generated;
            return generated;
        }

        private static float nx_rot(int x, float halfW, float ny, float c, float s)
        {
            float nx = (x + 0.5f - halfW) / halfW;
            return nx * c + ny * s;
        }

        private static float ny_rot(int x, float halfW, float ny, float s, float c)
        {
            float nx = (x + 0.5f - halfW) / halfW;
            return nx * s + ny * c;
        }

        public UICardElement(PlayingCard card, bool interactive, float scale = 1f, Action<UICardElement> onCardPressed = null, Vector2? spawnOffset = null, float spawnRotation = 0f)
        {
            Card = card;
            Interactive = interactive;
            _baseScale = scale;
            _currentScale = spawnOffset.HasValue ? scale * 0.78f : scale;
            _onCardPressed = onCardPressed;
            _currentDrawOffset = spawnOffset ?? Vector2.Zero;
            _currentRotation = spawnRotation;

            Width.Set(56f * scale, 0f);
            Height.Set(80f * scale, 0f);
        }

        public override bool ContainsPoint(Vector2 point)
        {
            CalculatedStyle dim = GetDimensions();
            float centerX = dim.X + dim.Width * 0.5f + _currentDrawOffset.X;
            float centerY = dim.Y + dim.Height * 0.5f + _currentDrawOffset.Y + _currentLift;
            float halfW = (56f * _currentScale) * 0.5f + 5f;
            float halfH = (80f * _currentScale) * 0.5f;

            return point.X >= centerX - halfW
                && point.X <= centerX + halfW
                && point.Y >= centerY - halfH - 14f
                && point.Y <= centerY + halfH + 10f;
        }

        public void SetScale(float scale)
        {
            _baseScale = scale;
            Width.Set(56f * scale, 0f);
            Height.Set(80f * scale, 0f);
        }

        public void SetSlideTarget(float targetLeft, float targetTop)
        {
            Vector2 oldPos = new Vector2(Left.Pixels, Top.Pixels) + _currentDrawOffset;
            Left.Set(targetLeft, 0f);
            Top.Set(targetTop, 0f);
            _currentDrawOffset = oldPos - new Vector2(targetLeft, targetTop);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            if (Interactive)
                _onCardPressed?.Invoke(this);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            _currentDrawOffset = Vector2.Lerp(_currentDrawOffset, Vector2.Zero, 0.22f);
            if (_currentDrawOffset.LengthSquared() < 0.1f)
                _currentDrawOffset = Vector2.Zero;

            _currentRotation = MathHelper.Lerp(_currentRotation, 0f, 0.22f);
            _currentScale = MathHelper.Lerp(_currentScale, _baseScale, 0.22f);

            float targetLift = IsSelected ? -16f : (IsMouseHovering && Interactive ? -8f : 0f);
            _currentLift = MathHelper.Lerp(_currentLift, targetLift, 0.28f);

            if (IsMouseHovering)
            {
                var mgr = CardGameManager.Instance;
                string tooltip = mgr.CurrentMode == CardGameMode.Uno
                    ? (mgr.IsUnoMercy ? Card.GetMercyFullName() : Card.GetUnoFullName())
                    : Card.GetFullName();
                Main.instance.MouseText(tooltip);
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            CalculatedStyle dim = GetDimensions();
            Vector2 center = new Vector2(dim.X + dim.Width * 0.5f, dim.Y + dim.Height * 0.5f) + _currentDrawOffset + new Vector2(0f, _currentLift);
            Vector2 size = new Vector2(56f * _currentScale, 80f * _currentScale);
            Rectangle rect = new Rectangle((int)(center.X - size.X * 0.5f), (int)(center.Y - size.Y * 0.5f), (int)size.X, (int)size.Y);

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            int pad = IsSelected ? 3 : 2;
            Color borderColor = IsSelected ? Color.Gold : (IsMouseHovering && Interactive ? Color.Yellow : new Color(20, 20, 30));
            spriteBatch.Draw(pixel, new Rectangle(rect.X - pad, rect.Y - pad, rect.Width + pad * 2, rect.Height + pad * 2), borderColor);

            var mgr = CardGameManager.Instance;
            bool isUno = mgr.CurrentMode == CardGameMode.Uno;
            if (isUno)
            {
                if (mgr.IsUnoMercy && ModContent.HasAsset(UnoMercySheetPath))
                {
                    Texture2D mercySheet = ModContent.Request<Texture2D>(UnoMercySheetPath, AssetRequestMode.ImmediateLoad).Value;
                    if (mercySheet != null && mercySheet.Width > 0 && mercySheet.Height >= UnoMercyTotalFrames)
                    {
                        int frameW = mercySheet.Width;
                        int frameH = mercySheet.Height / UnoMercyTotalFrames;
                        Rectangle faceSrc = Card.GetMercySheetSourceRect(frameW, frameH);
                        Vector2 origin = new Vector2(frameW * 0.5f, frameH * 0.5f);
                        Vector2 drawScale = new Vector2((56f / frameW) * _currentScale, (80f / frameH) * _currentScale);

                        if (!Card.IsMercyWild)
                        {
                            Texture2D baseTex = GetOrCreateMercyBaseTexture(mercySheet, Card.MercyUnoCol);
                            if (baseTex != null)
                                spriteBatch.Draw(baseTex, center, null, Color.White, _currentRotation, origin, drawScale, SpriteEffects.None, 0f);

                            spriteBatch.Draw(mercySheet, center, faceSrc, Color.White, _currentRotation, origin, drawScale, SpriteEffects.None, 0f);
                        }
                        else
                        {
                            spriteBatch.Draw(mercySheet, center, faceSrc, Color.White, _currentRotation, origin, drawScale, SpriteEffects.None, 0f);
                        }
                        return;
                    }
                }

                if (!mgr.IsUnoMercy && ModContent.HasAsset(UnoSheetPath))
                {
                    Texture2D unoSheet = ModContent.Request<Texture2D>(UnoSheetPath, AssetRequestMode.ImmediateLoad).Value;
                    if (unoSheet != null && unoSheet.Width > 0 && unoSheet.Height >= 16)
                    {
                        int frameW = unoSheet.Width;
                        int frameH = unoSheet.Height / 16;
                        Rectangle src = Card.GetUnoSheetSourceRect(frameW, frameH);
                        Vector2 origin = new Vector2(frameW * 0.5f, frameH * 0.5f);
                        Vector2 drawScale = new Vector2((56f / frameW) * _currentScale, (80f / frameH) * _currentScale);

                        if (!Card.IsUnoWild)
                        {
                            Rectangle baseSrc = new Rectangle(0, 0, frameW, frameH);
                            spriteBatch.Draw(unoSheet, center, baseSrc, Color.White, _currentRotation, origin, drawScale, SpriteEffects.None, 0f);
                            spriteBatch.Draw(unoSheet, center, src, Card.GetUnoTintColor(), _currentRotation, origin, drawScale, SpriteEffects.None, 0f);

                            if (ModContent.HasAsset(UnoOverlayPath))
                            {
                                Texture2D unoOverlay = ModContent.Request<Texture2D>(UnoOverlayPath, AssetRequestMode.ImmediateLoad).Value;
                                if (unoOverlay != null && unoOverlay.Width > 0 && unoOverlay.Height >= 13)
                                {
                                    int overlayFrames = unoOverlay.Height == unoSheet.Height ? 16 : 13;
                                    int overlayFrameW = unoOverlay.Width;
                                    int overlayFrameH = unoOverlay.Height / overlayFrames;
                                    int overlayIdx = overlayFrames == 16 ? (int)Card.UnoVal + 1 : (int)Card.UnoVal;

                                    if (overlayIdx >= 0 && overlayIdx < overlayFrames)
                                    {
                                        Rectangle overlaySrc = new Rectangle(0, overlayIdx * overlayFrameH, overlayFrameW, overlayFrameH);
                                        Vector2 overlayOrigin = new Vector2(overlayFrameW * 0.5f, overlayFrameH * 0.5f);
                                        Vector2 overlayScale = new Vector2((56f / overlayFrameW) * _currentScale, (80f / overlayFrameH) * _currentScale);
                                        spriteBatch.Draw(unoOverlay, center, overlaySrc, Color.White, _currentRotation, overlayOrigin, overlayScale, SpriteEffects.None, 0f);
                                    }
                                }
                            }
                        }
                        else
                        {
                            spriteBatch.Draw(unoSheet, center, src, Color.White, _currentRotation, origin, drawScale, SpriteEffects.None, 0f);
                        }
                        return;
                    }
                }

                bool fallbackWild = mgr.IsUnoMercy ? Card.IsMercyWild : Card.IsUnoWild;
                Color fallbackBg = fallbackWild
                    ? new Color(25, 25, 30)
                    : (mgr.IsUnoMercy ? Card.GetMercyTintColor() : Card.GetUnoTintColor());
                string fallbackText = mgr.IsUnoMercy ? Card.GetMercyValueName() : Card.GetUnoValueName();
                spriteBatch.Draw(pixel, rect, fallbackBg);
                Terraria.Utils.DrawBorderString(spriteBatch, fallbackText, new Vector2(rect.X + 5, rect.Y + 26), Color.White, 0.75f * _currentScale);
                return;
            }

            if (ModContent.HasAsset(SheetPath))
            {
                Texture2D sheet = ModContent.Request<Texture2D>(SheetPath, AssetRequestMode.ImmediateLoad).Value;
                if (sheet != null && sheet.Width >= 13 && sheet.Height >= 4)
                {
                    int frameW = sheet.Width / 13;
                    int frameH = sheet.Height / 4;
                    Rectangle src = Card.GetSheetSourceRect(frameW, frameH);

                    if (MathF.Abs(_currentRotation) < 0.001f)
                    {
                        spriteBatch.Draw(sheet, rect, src, Color.White);
                    }
                    else
                    {
                        Vector2 origin = new Vector2(frameW * 0.5f, frameH * 0.5f);
                        Vector2 drawScale = new Vector2((56f / frameW) * _currentScale, (80f / frameH) * _currentScale);
                        spriteBatch.Draw(sheet, center, src, Color.White, _currentRotation, origin, drawScale, SpriteEffects.None, 0f);
                    }
                    return;
                }
            }

            spriteBatch.Draw(pixel, rect, IsSelected ? new Color(255, 252, 220) : new Color(245, 242, 235));
            Color suitColor = Card.GetSuitColor();
            Terraria.Utils.DrawBorderString(spriteBatch, Card.GetRankName(), new Vector2(rect.X + 5, rect.Y + 6), suitColor, 0.78f * _currentScale);
            Terraria.Utils.DrawBorderString(spriteBatch, Card.GetSuitName(), new Vector2(rect.X + 5, rect.Y + 28), suitColor, 0.65f * _currentScale);
        }
    }

    public class FlyingCardBackElement : UIElement
    {
        private Vector2 _pos;
        private readonly Vector2 _target;
        private float _rotation;
        public bool Finished => Vector2.DistanceSquared(_pos, _target) < 9f;

        public FlyingCardBackElement(Vector2 startPos, Vector2 targetPos)
        {
            _pos = startPos;
            _target = targetPos;
            IgnoresMouseInteraction = true;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            _pos = Vector2.Lerp(_pos, _target, 0.22f);
            _rotation += 0.12f;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            CalculatedStyle parentDim = Parent.GetDimensions();
            Vector2 drawCenter = new Vector2(parentDim.X, parentDim.Y) + _pos;

            string activeBackPath = UICardElement.GetActiveBackPath();

            if (ModContent.HasAsset(activeBackPath))
            {
                Texture2D backTex = ModContent.Request<Texture2D>(activeBackPath, AssetRequestMode.ImmediateLoad).Value; Vector2 scale = new Vector2(56f / backTex.Width, 80f / backTex.Height);
                spriteBatch.Draw(backTex, drawCenter, null, Color.White * 0.9f, _rotation, backTex.Size() * 0.5f, scale, SpriteEffects.None, 0f);
            }
            else
            {
                Texture2D pixel = TextureAssets.MagicPixel.Value;
                Rectangle r = new Rectangle((int)drawCenter.X - 28, (int)drawCenter.Y - 40, 56, 80);
                spriteBatch.Draw(pixel, r, new Color(140, 35, 45));
            }
        }
    }

    public class UIDisposedDeckElement : UIPanel
    {
        private readonly Action _onClick;
        private float _hoverLift;

        public UIDisposedDeckElement(Action onClick)
        {
            _onClick = onClick;
            Width.Set(180f, 0f);
            Height.Set(198f, 0f);
            BackgroundColor = new Color(14, 32, 23, 225);
            BorderColor = new Color(25, 50, 38);
            SetPadding(0f);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            SoundEngine.PlaySound(SoundID.MenuOpen);
            _onClick?.Invoke();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;

            _hoverLift = MathHelper.Lerp(_hoverLift, IsMouseHovering ? -5f : 0f, 0.25f);
            ModeTheme theme = ModeTheme.ForMode(CardGameManager.Instance.CurrentMode);
            BorderColor = IsMouseHovering ? Color.Gold : theme.AccentBorder * 0.55f;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dim = GetDimensions();
            var mgr = CardGameManager.Instance;
            var disposed = mgr.DisposedPile;

            float centerX = dim.X + dim.Width * 0.5f;
            string title = CardGameLang.Get("UI.DisposedDeckTitle");
            UIFittedText.Draw(spriteBatch, title, new Vector2(centerX, dim.Y + 8f), dim.Width - 16f, 0.88f, Color.White, center: true);

            bool compact = dim.Height < 170f;
            int cardW = compact ? 54 : 68;
            int cardH = compact ? 76 : 96;
            float cardTop = compact ? dim.Y + 32f : dim.Y + 38f;

            int stackLayers = disposed.Count == 0 ? 1 : Math.Min(4, 1 + disposed.Count / 6);
            Vector2 baseCardPos = new Vector2(centerX - cardW * 0.5f - (stackLayers - 1) * 1.5f, cardTop + _hoverLift);
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            string activeBackPath = UICardElement.GetActiveBackPath();
            bool hasBackAsset = ModContent.HasAsset(activeBackPath);

            for (int i = 0; i < stackLayers; i++)
            {
                Rectangle cardRect = new Rectangle((int)baseCardPos.X + i * 3, (int)baseCardPos.Y - i * 2, cardW, cardH);

                if (disposed.Count == 0)
                {
                    spriteBatch.Draw(pixel, cardRect, new Color(30, 55, 42, 140));
                }
                else if (hasBackAsset)
                {
                    Texture2D backTex = ModContent.Request<Texture2D>(activeBackPath, AssetRequestMode.ImmediateLoad).Value;
                    spriteBatch.Draw(backTex, cardRect, Color.White);
                }
                else
                {
                    spriteBatch.Draw(pixel, new Rectangle(cardRect.X - 2, cardRect.Y - 2, cardRect.Width + 4, cardRect.Height + 4), Color.Gold);
                    spriteBatch.Draw(pixel, cardRect, new Color(155, 35, 45));
                }
            }

            string countStr = CardGameLang.Get("UI.DisposedDeckCount", disposed.Count);
            string hintStr = CardGameLang.Get("UI.DisposedDeckClickHint");
            float countY = dim.Y + dim.Height - 40f;
            float hintY = dim.Y + dim.Height - 21f;

            UIFittedText.Draw(spriteBatch, countStr, new Vector2(centerX, countY), dim.Width - 16f, 0.84f, Color.Gold, center: true);
            UIFittedText.Draw(spriteBatch, hintStr, new Vector2(centerX, hintY), dim.Width - 16f, 0.76f, IsMouseHovering ? Color.Yellow : Color.LightGray, center: true);
        }
    }

    public class UIUnoColorSwatchButton : UIElement
    {
        private readonly UnoColor _color;
        private readonly Action _onPick;

        public UIUnoColorSwatchButton(UnoColor color, Action onPick)
        {
            _color = color;
            _onPick = onPick;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            SoundEngine.PlaySound(SoundID.MenuTick);
            _onPick?.Invoke();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
            {
                Main.LocalPlayer.mouseInterface = true;
                Main.instance.MouseText(CardGameLang.Get($"UnoColors.{_color}"));
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            CalculatedStyle dim = GetDimensions();
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Color swatch = CardGameManager.Instance.IsUnoMercy
                ? PlayingCard.GetUnoMercyColorTint(_color)
                : PlayingCard.GetUnoColorTint(_color);

            Rectangle r = new Rectangle((int)dim.X, (int)dim.Y, (int)dim.Width, (int)dim.Height);
            if (IsMouseHovering)
                spriteBatch.Draw(pixel, new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Color.White);

            spriteBatch.Draw(pixel, r, swatch);
        }
    }

    public class UIUnoCenterHud : UIElement
    {
        private static Texture2D _generatedArrowTex;

        public UIUnoCenterHud()
        {
            IgnoresMouseInteraction = true;
        }

        public static void UnloadTextures()
        {
            if (_generatedArrowTex != null)
            {
                Texture2D tex = _generatedArrowTex;
                _generatedArrowTex = null;
                Main.QueueMainThreadAction(() => tex.Dispose());
            }
        }

        private static Texture2D GetArrowTexture()
        {
            if (_generatedArrowTex != null && !_generatedArrowTex.IsDisposed)
                return _generatedArrowTex;

            const int w = 44;
            const int h = 30;
            bool[,] mask = new bool[w, h];
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float dy = MathF.Abs(y - cy);
                for (int x = 0; x < w; x++)
                {
                    bool inShaft = x >= 4 && x <= 25 && dy <= 5.2f;
                    bool inHead = x >= 23 && x <= 40 && dy <= (40 - x) * 0.78f;
                    mask[x, y] = inShaft || inHead;
                }
            }

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (mask[x, y])
                    {
                        bool topBevel = y < cy - 2f;
                        pixels[idx] = topBevel ? Color.White : new Color(225, 225, 225, 255);
                        continue;
                    }

                    bool nearFill = false;
                    for (int oy = -2; oy <= 2 && !nearFill; oy++)
                    {
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int nx = x + ox;
                            int ny = y + oy;
                            if (nx >= 0 && nx < w && ny >= 0 && ny < h && mask[nx, ny])
                            {
                                nearFill = true;
                                break;
                            }
                        }
                    }

                    pixels[idx] = nearFill ? new Color(16, 12, 18, 240) : Color.Transparent;
                }
            }

            _generatedArrowTex = new Texture2D(Main.graphics.GraphicsDevice, w, h);
            _generatedArrowTex.SetData(pixels);
            return _generatedArrowTex;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            var mgr = CardGameManager.Instance;
            if (mgr.CurrentMode != CardGameMode.Uno)
                return;

            CalculatedStyle dim = GetDimensions();
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            if (mgr.CenterPile.Count == 0)
            {
                UIFittedText.Draw(
                    spriteBatch,
                    CardGameLang.Get("UI.CenterPileEmpty"),
                    new Vector2(dim.X + dim.Width * 0.5f, dim.Y + dim.Height * 0.5f - 10f),
                    dim.Width - 32f,
                    0.96f,
                    Color.LightGray,
                    center: true);
                return;
            }

            PlayingCard topCard = mgr.CenterPile[mgr.CenterPile.Count - 1];
            Color activeCol = mgr.IsUnoMercy
                ? PlayingCard.GetUnoMercyColorTint(mgr.ActiveUnoColor)
                : PlayingCard.GetUnoColorTint(mgr.ActiveUnoColor);
            string colorName = CardGameLang.Get($"UnoColors.{mgr.ActiveUnoColor}").ToUpperInvariant();
            string topName = mgr.IsUnoMercy ? topCard.GetMercyFullName() : topCard.GetUnoFullName();

            float t = (float)Main.timeForVisualEffects;
            float pulse = 0.5f + 0.5f * MathF.Sin(t * 0.12f);

            Rectangle topBar = new Rectangle((int)dim.X + 4, (int)dim.Y + 4, (int)dim.Width - 8, 36);
            spriteBatch.Draw(pixel, topBar, new Color(18, 8, 12, 210));
            spriteBatch.Draw(pixel, new Rectangle(topBar.X, topBar.Bottom - 2, topBar.Width, 2), activeCol * 0.75f);

            Rectangle colorPill = new Rectangle(topBar.X + 8, topBar.Y + 4, 152, 28);
            spriteBatch.Draw(pixel, new Rectangle(colorPill.X - 2, colorPill.Y - 2, colorPill.Width + 4, colorPill.Height + 4), Color.Lerp(activeCol, Color.White, pulse * 0.35f));
            spriteBatch.Draw(pixel, colorPill, activeCol * 0.28f);
            Rectangle swatch = new Rectangle(colorPill.X + 6, colorPill.Y + 5, 22, 18);
            spriteBatch.Draw(pixel, new Rectangle(swatch.X - 1, swatch.Y - 1, swatch.Width + 2, swatch.Height + 2), Color.White);
            spriteBatch.Draw(pixel, swatch, activeCol);
            UIFittedText.Draw(spriteBatch, colorName, new Vector2(swatch.Right + 10f, colorPill.Y + 4f), colorPill.Width - 42f, 0.96f, Color.Lerp(activeCol, Color.White, 0.35f), center: false);

            Rectangle cardPill = new Rectangle(colorPill.Right + 12, topBar.Y + 4, 240, 28);
            spriteBatch.Draw(pixel, cardPill, new Color(48, 22, 28, 210));
            spriteBatch.Draw(pixel, new Rectangle(cardPill.X, cardPill.Y, 4, cardPill.Height), activeCol);
            UIFittedText.Draw(spriteBatch, topName, new Vector2(cardPill.X + 12f, cardPill.Y + 4f), cardPill.Width - 18f, 0.96f, Color.White, center: false);

            bool stackingActive = mgr.IsUnoMercy || mgr.UnoAllowStacking;
            bool lowerStackingAllowed = mgr.IsUnoMercy ? mgr.MercyAllowLowerStacking : mgr.UnoAllowLowerStacking;

            if (stackingActive && mgr.UnoPendingDrawCount > 0)
            {
                Rectangle stackPill = new Rectangle(topBar.Right - 196, topBar.Y + 3, 188, 30);
                Color warnBg = Color.Lerp(new Color(165, 24, 24, 245), new Color(235, 95, 25, 255), pulse);
                Color warnBorder = Color.Lerp(Color.Gold, Color.White, pulse);
                spriteBatch.Draw(pixel, new Rectangle(stackPill.X - 2, stackPill.Y - 2, stackPill.Width + 4, stackPill.Height + 4), warnBorder);
                spriteBatch.Draw(pixel, stackPill, warnBg);
                string stackText = !lowerStackingAllowed
                    ? CardGameLang.Get("UI.UnoMercyStackBadge", mgr.UnoPendingDrawCount, Math.Max(2, mgr.UnoLastStackDrawValue))
                    : CardGameLang.Get("UI.UnoStackBadge", mgr.UnoPendingDrawCount);
                UIFittedText.Draw(
                    spriteBatch,
                    stackText,
                    new Vector2(stackPill.X + stackPill.Width * 0.5f, stackPill.Y + 5f),
                    stackPill.Width - 12f,
                    0.94f,
                    Color.White,
                    center: true);
            }
            else if (mgr.IsUnoMercy)
            {
                Rectangle mercyPill = new Rectangle(topBar.Right - 178, topBar.Y + 4, 170, 28);
                spriteBatch.Draw(pixel, new Rectangle(mercyPill.X - 1, mercyPill.Y - 1, mercyPill.Width + 2, mercyPill.Height + 2), new Color(245, 165, 35));
                spriteBatch.Draw(pixel, mercyPill, new Color(150, 18, 18, 235));
                UIFittedText.Draw(
                    spriteBatch,
                    CardGameLang.Get(mgr.MercyEnableKnockout ? "UI.UnoMercyBadge" : "UI.UnoMercyNoKoBadge"),
                    new Vector2(mercyPill.X + mercyPill.Width * 0.5f, mercyPill.Y + 5f),
                    mercyPill.Width - 10f,
                    0.82f,
                    new Color(255, 215, 70),
                    center: true);
            }
            else if (mgr.UnoAllowStacking)
            {
                Rectangle funPill = new Rectangle(topBar.Right - 134, topBar.Y + 5, 126, 26);
                spriteBatch.Draw(pixel, funPill, new Color(130, 50, 20, 215));
                UIFittedText.Draw(
                    spriteBatch,
                    CardGameLang.Get("UI.UnoFunModeBadge"),
                    new Vector2(funPill.X + funPill.Width * 0.5f, funPill.Y + 4f),
                    funPill.Width - 10f,
                    0.8f,
                    Color.Gold,
                    center: true);
            }

            float stageCenterX = dim.X + dim.Width * 0.5f;
            float stageCenterY = dim.Y + 42f + (dim.Height - 48f) * 0.5f;
            Rectangle cardHalo = new Rectangle((int)(stageCenterX - 44f), (int)(stageCenterY - 56f), 88, 112);
            spriteBatch.Draw(pixel, cardHalo, activeCol * (0.16f + 0.08f * pulse));

            Texture2D arrowTex = GetArrowTexture();
            Vector2 arrowOrigin = arrowTex.Size() * 0.5f;
            bool clockwise = mgr.UnoPlayDirection >= 0;
            SpriteEffects arrowFx = clockwise ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            float dirSign = clockwise ? 1f : -1f;

            for (int side = -1; side <= 1; side += 2)
            {
                int seqIdx = side == -1 ? 0 : 1;
                float phase = (t * 0.10f) - (clockwise ? seqIdx : (1 - seqIdx)) * 0.85f;
                float wave = 0.5f + 0.5f * MathF.Sin(phase);
                float drift = MathF.Sin(phase) * 4f * dirSign;

                Vector2 pos = new Vector2(stageCenterX + side * 98f + drift, stageCenterY);
                float scale = 0.92f + wave * 0.16f;
                Color tint = Color.Lerp(activeCol * 0.65f, Color.Lerp(activeCol, Color.White, 0.35f), wave);

                spriteBatch.Draw(arrowTex, pos, null, tint, 0f, arrowOrigin, scale, arrowFx, 0f);
            }
        }
    }
    public class UIRulesRowElement : UIPanel
    {
        private readonly string _title;
        private readonly string _description;
        private readonly Color _accent;
        private readonly float _previewWidth;

        public UIRulesRowElement(string title, string description, Color accent, float rowWidth, float rowHeight, params PlayingCard[] exampleCards)
        {
            _title = title;
            _description = description;
            _accent = accent;

            Width.Set(rowWidth, 0f);
            Height.Set(rowHeight, 0f);
            BackgroundColor = new Color(22, 30, 42, 225);
            BorderColor = accent * 0.65f;
            SetPadding(0f);

            const float cardScale = 0.85f;
            float cardW = 56f * cardScale;
            float cardH = 80f * cardScale;

            if (exampleCards != null && exampleCards.Length > 0)
            {
                float step = exampleCards.Length <= 1 ? 0f : Math.Min(cardW + 6f, (320f - cardW) / (exampleCards.Length - 1));
                float totalW = cardW + (exampleCards.Length - 1) * step;
                _previewWidth = totalW + 24f;
                float startX = rowWidth - totalW - 14f;
                float topY = (rowHeight - cardH) * 0.5f;

                for (int i = 0; i < exampleCards.Length; i++)
                {
                    var cardElem = new UICardElement(exampleCards[i], interactive: false, scale: cardScale);
                    cardElem.Left.Set(startX + i * step, 0f);
                    cardElem.Top.Set(topY, 0f);
                    Append(cardElem);
                }
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dim = GetDimensions();

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            spriteBatch.Draw(pixel, new Rectangle((int)dim.X + 2, (int)dim.Y + 3, 5, (int)dim.Height - 6), _accent);

            float textMaxW = dim.Width - _previewWidth - 28f;
            UIFittedText.Draw(spriteBatch, _title, new Vector2(dim.X + 16f, dim.Y + 8f), textMaxW, 0.94f, Color.Gold, center: false);

            Rectangle descBounds = new Rectangle(
                (int)dim.X + 16,
                (int)dim.Y + 32,
                (int)Math.Max(60f, textMaxW),
                (int)dim.Height - 40);

            UIFittedText.DrawWrapped(spriteBatch, _description, descBounds, 0.84f, Color.White, maxLines: 4);
        }
    }
    public class UIMercySettingRowElement : UIPanel
    {
        private readonly string _title;
        private readonly string _description;
        private readonly Color _accent;

        public UIMercySettingRowElement(string title, string description, Color accent, float rowWidth, float rowHeight, bool isOn, bool canEdit, Action onToggle)
        {
            _title = title;
            _description = description;
            _accent = accent;

            Width.Set(rowWidth, 0f);
            Height.Set(rowHeight, 0f);
            BackgroundColor = new Color(26, 14, 18, 230);
            BorderColor = accent * 0.7f;
            SetPadding(0f);

            var toggleBtn = new ResponsiveButton(
                CardGameLang.Get(isOn ? "UI.SettingOnButton" : "UI.SettingOffButton"),
                0.88f,
                onToggle)
            {
                IsDisabled = !canEdit,
                BaseColor = isOn ? new Color(36, 138, 66, 245) : new Color(125, 36, 40, 245),
                HoverColor = isOn ? new Color(52, 180, 88, 255) : new Color(175, 54, 58, 255),
                BaseBorderColor = isOn ? Color.Gold : new Color(45, 25, 30)
            };
            toggleBtn.SetBounds(rowWidth - 124f, (rowHeight - 40f) * 0.5f, 108f, 40f);
            Append(toggleBtn);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dim = GetDimensions();

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            spriteBatch.Draw(pixel, new Rectangle((int)dim.X + 2, (int)dim.Y + 3, 5, (int)dim.Height - 6), _accent);

            float textMaxW = dim.Width - 156f;
            UIFittedText.Draw(spriteBatch, _title, new Vector2(dim.X + 16f, dim.Y + 12f), textMaxW, 0.96f, Color.Gold, center: false);

            Rectangle descBounds = new Rectangle(
                (int)dim.X + 16,
                (int)dim.Y + 38,
                (int)Math.Max(60f, textMaxW),
                (int)dim.Height - 46);

            UIFittedText.DrawWrapped(spriteBatch, _description, descBounds, 0.86f, Color.White, maxLines: 3);
        }
    }
}