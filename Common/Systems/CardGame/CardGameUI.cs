using System;
using System.Collections.Generic;
using System.Linq;
using HendecamMod.Networking.Packets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace HendecamMod.Common.Systems.CardGame
{
    [Autoload(Side = ModSide.Client)]
    public class CardGameUISystem : ModSystem
    {
        internal UserInterface CardTableInterface;
        internal CardGameUIState CardTableUI;

        private float _uiAnimProgress;
        private bool _isClosing;

        public override void PostSetupContent()
        {
            if (!Main.dedServ)
                EnsureInitialized();
        }

        public override void Unload()
        {
            UIUnoCenterHud.UnloadTextures();
            UICardElement.UnloadTextures();
            CardTableInterface = null;
            CardTableUI = null;
        }

        private void EnsureInitialized()
        {
            CardTableInterface ??= new UserInterface();
            if (CardTableUI == null)
            {
                CardTableUI = new CardGameUIState();
                CardTableUI.Activate();
            }
        }

        public void OpenTableUI()
        {
            EnsureInitialized();
            CardGameManager.Instance.HasPendingInvite = false;
            _isClosing = false;
            CardTableUI.PrepareOpen();
            if (CardTableInterface.CurrentState == null)
            {
                _uiAnimProgress = 0.01f;
                CardTableInterface.SetState(CardTableUI);
                SoundEngine.PlaySound(SoundID.MenuOpen);
            }
        }

        public void OpenInviteUI()
        {
            EnsureInitialized();
            _isClosing = false;
            CardTableUI.PrepareOpen();
            if (CardTableInterface.CurrentState == null)
            {
                _uiAnimProgress = 0.01f;
                CardTableInterface.SetState(CardTableUI);
            }
        }

        public void CloseUI()
        {
            if (CardTableInterface?.CurrentState != null && !_isClosing)
            {
                CardTableUI.StopDragging();
                _isClosing = true;
                SoundEngine.PlaySound(SoundID.MenuClose);
            }
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (CardTableInterface?.CurrentState == null)
                return;

            if (_isClosing)
            {
                _uiAnimProgress = MathHelper.Lerp(_uiAnimProgress, 0f, 0.25f);
                if (_uiAnimProgress <= 0.03f)
                {
                    _uiAnimProgress = 0f;
                    _isClosing = false;
                    CardTableUI.ResetSubViews();
                    CardTableInterface.SetState(null);
                    return;
                }
            }
            else
            {
                _uiAnimProgress = MathHelper.Lerp(_uiAnimProgress, 1f, 0.2f);
                if (_uiAnimProgress > 0.995f)
                    _uiAnimProgress = 1f;
            }

            CardTableUI.SetAnimationProgress(_uiAnimProgress);
            CardTableInterface.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "HendecamMod: Card Game",
                    delegate
                    {
                        if (CardTableInterface?.CurrentState != null)
                            CardTableInterface.Draw(Main.spriteBatch, new GameTime());
                        return true;
                    },
                    InterfaceScaleType.UI)
                );
            }
        }
    }

    public readonly struct ModeTheme
    {
        public readonly Color MainBg;
        public readonly Color HeaderBg;
        public readonly Color SubHeaderBg;
        public readonly Color CenterBg;
        public readonly Color HandBg;
        public readonly Color SeatBg;
        public readonly Color SeatHoverBg;
        public readonly Color AccentBorder;

        public ModeTheme(Color mainBg, Color headerBg, Color subHeaderBg, Color centerBg, Color handBg, Color seatBg, Color seatHoverBg, Color accentBorder)
        {
            MainBg = mainBg;
            HeaderBg = headerBg;
            SubHeaderBg = subHeaderBg;
            CenterBg = centerBg;
            HandBg = handBg;
            SeatBg = seatBg;
            SeatHoverBg = seatHoverBg;
            AccentBorder = accentBorder;
        }

        public static ModeTheme ForMode(CardGameMode mode)
        {
            if (mode == CardGameMode.Uno && CardGameManager.Instance?.IsUnoMercy == true)
            {
                return new ModeTheme(
                    new Color(34, 10, 14, 248),
                    new Color(18, 6, 8, 255),
                    new Color(26, 8, 12, 248),
                    new Color(22, 7, 10, 232),
                    new Color(28, 9, 13, 232),
                    new Color(48, 16, 20, 230),
                    new Color(72, 24, 28, 248),
                    new Color(235, 55, 40)
                );
            }

            return mode switch
            {
                CardGameMode.TexasHoldEm => new ModeTheme(
                    new Color(18, 28, 48, 245),
                    new Color(10, 16, 30, 255),
                    new Color(14, 22, 38, 245),
                    new Color(12, 20, 36, 228),
                    new Color(15, 24, 42, 228),
                    new Color(24, 38, 64, 225),
                    new Color(36, 56, 92, 245),
                    new Color(80, 150, 235)
                ),
                CardGameMode.Uno => new ModeTheme(
                    new Color(52, 20, 24, 245),
                    new Color(32, 10, 14, 255),
                    new Color(42, 15, 18, 245),
                    new Color(36, 12, 16, 228),
                    new Color(44, 16, 20, 228),
                    new Color(68, 26, 30, 225),
                    new Color(92, 36, 42, 245),
                    new Color(240, 85, 75)
                ),
                _ => new ModeTheme(
                    new Color(20, 46, 34, 245),
                    new Color(12, 28, 20, 255),
                    new Color(16, 36, 26, 245),
                    new Color(14, 32, 23, 228),
                    new Color(16, 38, 28, 228),
                    new Color(32, 64, 48, 225),
                    new Color(48, 92, 70, 245),
                    new Color(65, 165, 110)
                )
            };
        }
    }

    public class CardGameUIState : UIState
    {
        private const float PanelWidth = 1120f;
        private const float PanelHeight = 700f;
        private const float SidePad = 16f;
        private const float InnerWidth = PanelWidth - SidePad * 2f;

        private const float TitleBarHeight = 36f;
        private const float ModeBarHeight = 42f;
        private const float StatusBoxHeight = 62f;
        private const float BodyTop = TitleBarHeight + ModeBarHeight + StatusBoxHeight + 12f;

        private const float DisposedWidth = 180f;
        private const float CenterGap = 12f;
        private const float CenterTableWidth = InnerWidth - DisposedWidth - CenterGap;

        private const float HandCardScale = 1.20f;

        private UIPanel _mainPanel;
        private UIPanel _topHeader;
        private UIPanel _modeBarPanel;
        private ResponsiveButton _tabPresidentBtn;
        private ResponsiveButton _tabHoldEmBtn;
        private ResponsiveButton _tabUnoBtn;
        private ResponsiveButton _mercySettingsBtn;

        private ResponsiveButton _unoSettingsBtn;
        private UIPanel _unoSettingsDrawerPanel;
        private bool _showUnoSettings;
        private int _lastUnoSettingsMask = -1;

        private UIPanel _rouletteRevealPanel;
        private UIText _rouletteRevealHeader;
        private UIElement _rouletteCardsContainer;
        private List<byte> _lastRenderedRouletteCards = new List<byte>();
        private bool _lastRouletteResolving;

        private UIPanel _mercySettingsDrawerPanel;
        private bool _showMercySettings;
        private int _lastMercySettingsMask = -1;
        private UIText _titleText;
        private UIText _potInfoText;
        private UIStatusBox _statusBox;
        private UIElement _tableBodyContainer;

        private Vector2 _basePanelPos = new Vector2(120f, 40f);
        private float _animProgress = 1f;
        private bool _isDragging;
        private Vector2 _dragOffset;
        private bool _hasCenteredOnce;

        private ResponsiveButton _rulesBtn;
        private ResponsiveButton _exitBtn;
        private ResponsiveButton _testBotBtn;
        private ResponsiveButton _houseModeBtn;
        private ResponsiveButton _hardModeBtn;
        private ResponsiveButton _unoFunModeBtn;
        private ResponsiveButton _betBtn;
        private ResponsiveButton _dealCardsBtn;

        private UIPanel _centerTable;
        private UIUnoCenterHud _unoCenterHud;
        private UIPanel _handPanel;
        private ResponsiveButton _addBuyInBtn;
        private ResponsiveButton _sellItemBtn;
        private ResponsiveButton _retreatBtn;

        private ResponsiveButton _playBtn;
        private ResponsiveButton _passBtn;
        private ResponsiveButton _selfUnoBtn;
        private ResponsiveButton _forfeitBtn;

        private ResponsiveButton _holdEmCheckCallBtn;
        private ResponsiveButton _holdEmRaiseBtn;
        private ResponsiveButton _holdEmAllInBtn;

        private UIPanel _wildColorModal;
        private UIText _wildModalPrompt;
        private PlayingCard? _pendingWildCard;

        private UIPanel _swapTargetModal;
        private PlayingCard? _pendingSwapCard;
        private string _lastSwapModalKey = "";

        private UIPanel _inviteBanner;
        private UIText _inviteText;
        private UIText _inviteBuyInText;
        private ResponsiveButton _acceptBtn;
        private ResponsiveButton _declineBtn;

        private UIPanel _disposedDrawerPanel;
        private UIPanel _rulesDrawerPanel;
        private UIDisposedDeckElement _disposedDeckWidget;
        private UIElement _handContainer;
        private UIText _handHeader;
        private UIElement _pileContainer;
        private UIText _pileComboText;

        private readonly UISeatElement[] _seatPanels = new UISeatElement[CardGameManager.MaxSeats];
        private readonly ResponsiveButton[] _catchUnoButtons = new ResponsiveButton[CardGameManager.MaxSeats];

        private readonly List<FlyingCardBackElement> _flyingDiscards = new List<FlyingCardBackElement>();
        private readonly Dictionary<byte, UICardElement> _activeHandElements = new Dictionary<byte, UICardElement>();

        private bool _showDisposedViewer;
        private bool _showRulesViewer;
        private bool _wasGameInProgress;
        private int _lastDisposedCount;
        private CardGameMode _lastRenderedMode = (CardGameMode)255;
        private UnoVariant _lastRenderedUnoVariant = (UnoVariant)255;
        private readonly HashSet<byte> _selectedHandCardIds = new HashSet<byte>();
        private List<byte> _lastRenderedHand = new List<byte>();
        private List<byte> _lastRenderedPile = new List<byte>();

        public void StopDragging() => _isDragging = false;

        public void ResetSubViews()
        {
            _showDisposedViewer = false;
            _showRulesViewer = false;
            _showUnoSettings = false;
            _pendingWildCard = null;
            _pendingSwapCard = null;
            _lastSwapModalKey = "";
            _lastRenderedRouletteCards.Clear();
            _disposedDrawerPanel?.Remove();
            _rulesDrawerPanel?.Remove();
            _unoSettingsDrawerPanel?.Remove();
            _swapTargetModal?.Remove();
            _rouletteRevealPanel?.Remove();
            if (_tableBodyContainer != null && _tableBodyContainer.Parent == null)
                _mainPanel.Append(_tableBodyContainer);
        }

        private static string GetUnoVariantButtonLabel(UnoVariant variant) => variant == UnoVariant.NoMercy
            ? CardGameLang.Get("UI.UnoVariantMercyButton")
            : CardGameLang.Get("UI.UnoVariantStandardButton");
        



        public void SetAnimationProgress(float progress)
        {
            _animProgress = Math.Clamp(progress, 0f, 1f);
            float eased = 1f - MathF.Pow(1f - _animProgress, 3f);
            float slideOffsetY = (1f - eased) * 44f;

            ModeTheme theme = ModeTheme.ForMode(CardGameManager.Instance.CurrentMode);
            _mainPanel.Left.Set(_basePanelPos.X, 0f);
            _mainPanel.Top.Set(_basePanelPos.Y + slideOffsetY, 0f);
            _mainPanel.BackgroundColor = theme.MainBg * eased;
            _mainPanel.Recalculate();
        }

        public void PrepareOpen()
        {
            _isDragging = false;
            ResetSubViews();
            if (!_hasCenteredOnce && Main.screenWidth > 0 && Main.screenHeight > 0)
            {
                _hasCenteredOnce = true;
                _basePanelPos = new Vector2(
                    Math.Max(8f, (Main.screenWidth - PanelWidth) * 0.5f),
                    Math.Max(8f, (Main.screenHeight - PanelHeight) * 0.5f));
            }
            RefreshStaticLocalization();
            SyncActiveViewMode();
            SetAnimationProgress(_animProgress);
        }

        private void RefreshStaticLocalization()
        {
            var mgr = CardGameManager.Instance;
            _tabPresidentBtn?.SetText(CardGameLang.Get("UI.TabPresident"));
            _tabHoldEmBtn?.SetText(CardGameLang.Get("UI.TabHoldEm"));
            _tabUnoBtn?.SetText(CardGameLang.Get(mgr.IsUnoMercy ? "UI.TabUnoMercy" : "UI.TabUno"));
            _rulesBtn?.SetText(CardGameLang.Get("UI.RulesButton"));
            _exitBtn?.SetText(CardGameLang.Get("UI.ExitButton"));
            _testBotBtn?.SetText(CardGameLang.Get("UI.BotModeButton"));
            _houseModeBtn?.SetText(CardGameLang.Get("UI.HouseModeButton"));
            _hardModeBtn?.SetText(CardGameLang.Get(mgr.HardMode ? "UI.HardModeOnButton" : "UI.HardModeOffButton"));
            _unoFunModeBtn?.SetText(GetUnoVariantButtonLabel(mgr.ActiveUnoVariant));
            _betBtn?.SetText(CardGameLang.Get("UI.BetButton", CardGameLang.FormatCoins(mgr.BetAmountCopper)));
            _addBuyInBtn?.SetText(CardGameLang.Get("UI.AddBuyInButton"));
            _sellItemBtn?.SetText(CardGameLang.Get("UI.SellItemButton"));
            _retreatBtn?.SetText(CardGameLang.Get("UI.RetreatButton"));
            _dealCardsBtn?.SetText(CardGameLang.Get("UI.StartGameButton"));
            _selfUnoBtn?.SetText(CardGameLang.Get("UI.CallUnoSelfButton"));
            _forfeitBtn?.SetText(CardGameLang.Get(mgr.CurrentMode == CardGameMode.TexasHoldEm ? "UI.FoldButton" : "UI.ForfeitButton"));
            _holdEmAllInBtn?.SetText(CardGameLang.Get("UI.AllInButton"));
            _handHeader?.SetText(CardGameLang.Get("UI.YourHandHeader"));
            _acceptBtn?.SetText(CardGameLang.Get("UI.AcceptButton"));
            _declineBtn?.SetText(CardGameLang.Get("UI.DeclineButton"));
            _mercySettingsBtn?.SetText(CardGameLang.Get("UI.MercySettingsButton"));
            _unoSettingsBtn?.SetText(CardGameLang.Get("UI.UnoSettingsButton"));
            for (int i = 0; i < CardGameManager.MaxSeats; i++)
                _catchUnoButtons[i]?.SetText(CardGameLang.Get("UI.CatchUnoButton"));
        }

        public void SyncActiveViewMode()
        {
            var mgr = CardGameManager.Instance;
            if (mgr.HasPendingInvite)
            {
                _mainPanel.Remove();
                _inviteText.SetText(CardGameLang.Get("UI.InviteHeader", mgr.PendingInviteHostName));
                int buyIn = mgr.PendingInviteBetCopper > 0 ? mgr.PendingInviteBetCopper : mgr.BetAmountCopper;
                _inviteBuyInText.SetText(CardGameLang.Get("UI.InviteBuyInSubheader", CardGameLang.FormatCoins(buyIn)));
                if (_inviteBanner.Parent == null)
                    Append(_inviteBanner);
            }
            else
            {
                _inviteBanner.Remove();
                if (_mainPanel.Parent == null)
                    Append(_mainPanel);
            }
        }

        public override void OnInitialize()
        {
            _mainPanel = new UIPanel();
            _mainPanel.Width.Set(PanelWidth, 0f);
            _mainPanel.Height.Set(PanelHeight, 0f);
            _mainPanel.Left.Set(_basePanelPos.X, 0f);
            _mainPanel.Top.Set(_basePanelPos.Y, 0f);
            _mainPanel.SetPadding(0f);

            _topHeader = new UIPanel();
            _topHeader.Width.Set(PanelWidth, 0f);
            _topHeader.Height.Set(TitleBarHeight, 0f);
            _topHeader.SetPadding(0f);
            _topHeader.OnLeftMouseDown += (evt, _) =>
            {
                if (evt.Target == _topHeader)
                {
                    _isDragging = true;
                    _dragOffset = new Vector2(evt.MousePosition.X - _basePanelPos.X, evt.MousePosition.Y - _basePanelPos.Y);
                }
            };
            _topHeader.OnLeftMouseUp += (_, _) => _isDragging = false;
            _mainPanel.Append(_topHeader);

            _titleText = new UIText(CardGameLang.Get("UI.TitleDraggable"), 0.94f)
            {
                HAlign = 0.5f,
                VAlign = 0.5f,
                IgnoresMouseInteraction = true
            };
            _topHeader.Append(_titleText);

            _rulesBtn = new ResponsiveButton(CardGameLang.Get("UI.RulesButton"), 0.88f, () =>
            {
                _showDisposedViewer = false;
                _showUnoSettings = false;
                _showRulesViewer = !_showRulesViewer;
                RebuildModals();
            })
            {
                BaseColor = new Color(45, 95, 145, 245),
                HoverColor = new Color(65, 130, 195, 255),
                BaseBorderColor = Color.Gold
            };
            _rulesBtn.SetBounds(PanelWidth - 90f, 4f, 30f, 28f);
            _mainPanel.Append(_rulesBtn);

            _exitBtn = new ResponsiveButton(CardGameLang.Get("UI.ExitButton"), 0.85f, () =>
            {
                CardGameManager.Instance.RequestLeaveTable();
                ModContent.GetInstance<CardGameUISystem>().CloseUI();
            })
            {
                BaseColor = new Color(155, 42, 42, 245),
                HoverColor = new Color(205, 62, 62, 255)
            };
            _exitBtn.SetBounds(PanelWidth - 54f, 4f, 46f, 28f);
            _mainPanel.Append(_exitBtn);

            _modeBarPanel = new UIPanel();
            _modeBarPanel.Left.Set(0f, 0f);
            _modeBarPanel.Top.Set(TitleBarHeight, 0f);
            _modeBarPanel.Width.Set(PanelWidth, 0f);
            _modeBarPanel.Height.Set(ModeBarHeight, 0f);
            _modeBarPanel.SetPadding(0f);
            _mainPanel.Append(_modeBarPanel);

            _tabPresidentBtn = new ResponsiveButton(CardGameLang.Get("UI.TabPresident"), 0.82f, () => TrySwitchMode(CardGameMode.President));
            _tabPresidentBtn.SetBounds(16f, 5f, 124f, 32f);
            _modeBarPanel.Append(_tabPresidentBtn);

            _tabHoldEmBtn = new ResponsiveButton(CardGameLang.Get("UI.TabHoldEm"), 0.82f, () => TrySwitchMode(CardGameMode.TexasHoldEm));
            _tabHoldEmBtn.SetBounds(148f, 5f, 144f, 32f);
            _modeBarPanel.Append(_tabHoldEmBtn);

            _tabUnoBtn = new ResponsiveButton(CardGameLang.Get("UI.TabUno"), 0.82f, () => TrySwitchMode(CardGameMode.Uno));
            _tabUnoBtn.SetBounds(300f, 5f, 124f, 32f);
            _modeBarPanel.Append(_tabUnoBtn);

            _potInfoText = new UIText("", 0.88f)
            {
                Left = { Pixels = 442f },
                VAlign = 0.5f,
                TextColor = Color.Gold,
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _modeBarPanel.Append(_potInfoText);

            _statusBox = new UIStatusBox();
            _statusBox.Left.Set(SidePad, 0f);
            _statusBox.Top.Set(TitleBarHeight + ModeBarHeight + 6f, 0f);
            _statusBox.Width.Set(InnerWidth, 0f);
            _statusBox.Height.Set(StatusBoxHeight, 0f);
            _mainPanel.Append(_statusBox);

            _tableBodyContainer = new UIElement();
            _tableBodyContainer.Left.Set(0f, 0f);
            _tableBodyContainer.Top.Set(BodyTop, 0f);
            _tableBodyContainer.Width.Set(PanelWidth, 0f);
            _tableBodyContainer.Height.Set(PanelHeight - BodyTop, 0f);
            _mainPanel.Append(_tableBodyContainer);

            _testBotBtn = CreateBodyButton(CardGameLang.Get("UI.BotModeButton"), 16f, 0f, 98f, 36f, () =>
            {
                CardGameManager.Instance.SetupBotTestMode(Main.myPlayer);
                _selectedHandCardIds.Clear();
            });

            _houseModeBtn = CreateBodyButton(CardGameLang.Get("UI.HouseModeButton"), 122f, 0f, 102f, 36f, () =>
            {
                CardGameManager.Instance.RequestSetupHouseMode();
                _selectedHandCardIds.Clear();
            });
            _houseModeBtn.BaseColor = new Color(95, 45, 115, 240);
            _houseModeBtn.HoverColor = new Color(135, 65, 165, 255);

            _hardModeBtn = CreateBodyButton(CardGameLang.Get("UI.HardModeOffButton"), 232f, 0f, 118f, 36f, () =>
            {
                CardGameManager.Instance.RequestToggleHardMode();
            });

            _unoFunModeBtn = new ResponsiveButton(
                CardGameLang.Get("UI.UnoVariantStandardButton"),
                0.82f,
                onPress: () => CardGameManager.Instance.RequestCycleUnoVariant(1),
                onRightPress: () => CardGameManager.Instance.RequestCycleUnoVariant(-1));
            _unoFunModeBtn.SetBounds(232f, 0f, 138f, 36f);
            _tableBodyContainer.Append(_unoFunModeBtn);

            _unoSettingsBtn = CreateBodyButton(CardGameLang.Get("UI.UnoSettingsButton"), 378f, 0f, 102f, 36f, () =>
            {
                _showDisposedViewer = false;
                _showRulesViewer = false;
                _showUnoSettings = !_showUnoSettings;
                RebuildModals();
            });
            _unoSettingsBtn.BaseColor = new Color(95, 28, 38, 245);
            _unoSettingsBtn.HoverColor = new Color(145, 44, 56, 255);
            _unoSettingsBtn.BaseBorderColor = Color.Gold;

            _betBtn = new ResponsiveButton(
                CardGameLang.Get("UI.BetButton", CardGameLang.FormatCoins(CardGameManager.MinBetCopper)),
                0.8f,
                onPress: () => CardGameManager.Instance.CycleBetAmount(1),
                onRightPress: () => CardGameManager.Instance.CycleBetAmount(-1))
            {
                BaseColor = new Color(115, 88, 22, 240),
                HoverColor = new Color(155, 120, 32, 255),
                BaseBorderColor = Color.Gold
            };
            _betBtn.SetBounds(488f, 0f, 146f, 36f);
            _tableBodyContainer.Append(_betBtn);

            _dealCardsBtn = CreateBodyButton(CardGameLang.Get("UI.StartGameButton"), 642f, 0f, 112f, 36f, () =>
            {
                _selectedHandCardIds.Clear();
                _pendingWildCard = null;
                _pendingSwapCard = null;
                CardGameManager.Instance.RequestStartGame();
                SoundEngine.PlaySound(SoundID.Grab);
            });
            _dealCardsBtn.BaseColor = new Color(35, 115, 75, 245);
            _dealCardsBtn.HoverColor = new Color(50, 155, 100, 255);

            _playBtn = CreateBodyButton(CardGameLang.Get("UI.PlayHandButton"), 690f, 0f, 122f, 36f, OnPressPlayButton);
            _playBtn.BaseColor = new Color(35, 125, 65, 245);
            _playBtn.HoverColor = new Color(50, 170, 90, 255);

            _passBtn = CreateBodyButton(CardGameLang.Get("UI.PassTurnButton"), 820f, 0f, 118f, 36f, () =>
            {
                _pendingWildCard = null;
                _pendingSwapCard = null;
                CardGameManager.Instance.RequestPassTurn();
                _selectedHandCardIds.Clear();
            });
            _passBtn.BaseColor = new Color(125, 75, 35, 245);
            _passBtn.HoverColor = new Color(170, 105, 50, 255);

            _selfUnoBtn = CreateBodyButton(CardGameLang.Get("UI.CallUnoSelfButton"), 946f, 0f, 106f, 36f, () =>
            {
                var mgr = CardGameManager.Instance;
                int mySeat = mgr.GetLocalControlledSeat();
                if (mySeat >= 0)
                {
                    mgr.RequestCallUno(mySeat);
                    SoundEngine.PlaySound(SoundID.Item4);
                }
            });
            _selfUnoBtn.BaseColor = new Color(200, 120, 15, 245);
            _selfUnoBtn.HoverColor = new Color(245, 160, 30, 255);
            _selfUnoBtn.BaseBorderColor = Color.Gold;

            _holdEmCheckCallBtn = CreateBodyButton(CardGameLang.Get("UI.CheckButton"), 660f, 0f, 130f, 36f, () =>
            {
                CardGameManager.Instance.RequestHoldEmAction(HoldEmActionType.CheckOrCall);
            });
            _holdEmCheckCallBtn.BaseColor = new Color(35, 125, 65, 245);
            _holdEmCheckCallBtn.HoverColor = new Color(50, 170, 90, 255);

            _holdEmRaiseBtn = CreateBodyButton(CardGameLang.Get("UI.RaiseButton", "0"), 798f, 0f, 130f, 36f, () =>
            {
                CardGameManager.Instance.RequestHoldEmAction(HoldEmActionType.Raise);
            });
            _holdEmRaiseBtn.BaseColor = new Color(135, 95, 25, 245);
            _holdEmRaiseBtn.HoverColor = new Color(180, 130, 35, 255);

            _holdEmAllInBtn = CreateBodyButton(CardGameLang.Get("UI.AllInButton"), 936f, 0f, 80f, 36f, () =>
            {
                CardGameManager.Instance.RequestHoldEmAction(HoldEmActionType.AllIn);
            });
            _holdEmAllInBtn.BaseColor = new Color(155, 45, 25, 245);
            _holdEmAllInBtn.HoverColor = new Color(205, 65, 35, 255);

            _forfeitBtn = CreateBodyButton(CardGameLang.Get("UI.ForfeitButton"), 1020f, 0f, 84f, 36f, () =>
            {
                _pendingWildCard = null;
                _pendingSwapCard = null;
                CardGameManager.Instance.RequestForfeitRound();
                _selectedHandCardIds.Clear();
            });
            _forfeitBtn.BaseColor = new Color(135, 35, 45, 245);
            _forfeitBtn.HoverColor = new Color(185, 50, 60, 255);

            float seatGap = 12f;
            float seatWidth = (InnerWidth - seatGap * (CardGameManager.MaxSeats - 1)) / CardGameManager.MaxSeats;
            for (int i = 0; i < CardGameManager.MaxSeats; i++)
            {
                int seatIdx = i;
                float seatX = SidePad + i * (seatWidth + seatGap);

                var seatPanel = new UISeatElement(seatIdx, () =>
                {
                    if (!CardGameManager.Instance.GameInProgress && CardGameManager.Instance.IsLocalPlayerHost())
                        CardGameManager.Instance.CycleSeatConfiguration(seatIdx);
                });
                seatPanel.Left.Set(seatX, 0f);
                seatPanel.Top.Set(44f, 0f);
                seatPanel.Width.Set(seatWidth, 0f);
                seatPanel.Height.Set(104f, 0f);
                _seatPanels[i] = seatPanel;
                _tableBodyContainer.Append(seatPanel);

                var catchBtn = new ResponsiveButton(CardGameLang.Get("UI.CatchUnoButton"), 0.78f, () =>
                {
                    CardGameManager.Instance.RequestCallUno(seatIdx);
                    SoundEngine.PlaySound(SoundID.Item4);
                })
                {
                    BaseColor = new Color(165, 45, 30, 240),
                    HoverColor = new Color(220, 70, 45, 255),
                    BaseBorderColor = Color.Gold
                };
                catchBtn.SetBounds(seatX + (seatWidth - 196f) * 0.5f, 168f, 196f, 26f);
                _catchUnoButtons[i] = catchBtn;
            }

            _centerTable = new UIPanel();
            _centerTable.Width.Set(CenterTableWidth, 0f);
            _centerTable.Height.Set(198f, 0f);
            _centerTable.Left.Set(SidePad, 0f);
            _centerTable.Top.Set(158f, 0f);
            _centerTable.SetPadding(0f);
            _tableBodyContainer.Append(_centerTable);

            _unoCenterHud = new UIUnoCenterHud();
            _unoCenterHud.Width.Set(CenterTableWidth, 0f);
            _unoCenterHud.Height.Set(164f, 0f);
            _unoCenterHud.Left.Set(0f, 0f);
            _unoCenterHud.Top.Set(0f, 0f);

            _pileComboText = new UIText(CardGameLang.Get("UI.CenterPileEmpty"), 0.92f)
            {
                Left = { Pixels = 16f },
                Top = { Pixels = 8f },
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _centerTable.Append(_pileComboText);

            _pileContainer = new UIElement();
            _pileContainer.Width.Set(CenterTableWidth - 28f, 0f);
            _pileContainer.Height.Set(154f, 0f);
            _pileContainer.Left.Set(14f, 0f);
            _pileContainer.Top.Set(34f, 0f);
            _centerTable.Append(_pileContainer);

            _disposedDeckWidget = new UIDisposedDeckElement(() =>
            {
                _showRulesViewer = false;
                _showUnoSettings = false;
                _showDisposedViewer = !_showDisposedViewer;
                RebuildModals();
            });
            _disposedDeckWidget.Left.Set(SidePad + CenterTableWidth + CenterGap, 0f);
            _disposedDeckWidget.Top.Set(158f, 0f);
            _disposedDeckWidget.Width.Set(DisposedWidth, 0f);
            _disposedDeckWidget.Height.Set(198f, 0f);
            _tableBodyContainer.Append(_disposedDeckWidget);

            _handPanel = new UIPanel();
            _handPanel.Width.Set(InnerWidth, 0f);
            _handPanel.Height.Set(164f, 0f);
            _handPanel.Left.Set(SidePad, 0f);
            _handPanel.Top.Set(372f, 0f);
            _handPanel.SetPadding(0f);
            _tableBodyContainer.Append(_handPanel);

            _handHeader = new UIText(CardGameLang.Get("UI.YourHandHeader"), 0.9f)
            {
                Left = { Pixels = 16f },
                Top = { Pixels = 8f },
                IgnoresMouseInteraction = true
            };
            _handPanel.Append(_handHeader);

            _addBuyInBtn = new ResponsiveButton(CardGameLang.Get("UI.AddBuyInButton"), 0.76f, () =>
            {
                CardGameManager.Instance.RequestAddBuyIn();
            })
            {
                BaseColor = new Color(35, 95, 130, 240),
                HoverColor = new Color(55, 130, 175, 255)
            };
            _addBuyInBtn.SetBounds(InnerWidth - 360f, 5f, 112f, 26f);

            _sellItemBtn = new ResponsiveButton(CardGameLang.Get("UI.SellItemButton"), 0.76f, () =>
            {
                CardGameManager.Instance.RequestSellHeldItem();
            })
            {
                BaseColor = new Color(95, 75, 30, 240),
                HoverColor = new Color(145, 115, 45, 255)
            };
            _sellItemBtn.SetBounds(InnerWidth - 242f, 5f, 114f, 26f);

            _retreatBtn = new ResponsiveButton(CardGameLang.Get("UI.RetreatButton"), 0.76f, () =>
            {
                CardGameManager.Instance.RequestRetreatCashOut();
            })
            {
                BaseColor = new Color(135, 55, 35, 240),
                HoverColor = new Color(185, 80, 50, 255)
            };
            _retreatBtn.SetBounds(InnerWidth - 122f, 5f, 108f, 26f);

            _handContainer = new UIElement();
            _handContainer.Width.Set(InnerWidth - 28f, 0f);
            _handContainer.Height.Set(122f, 0f);
            _handContainer.Left.Set(14f, 0f);
            _handContainer.Top.Set(34f, 0f);
            _handPanel.Append(_handContainer);

            BuildWildColorModal();
            BuildSwapTargetModal();
            BuildRouletteRevealPanel();
            BuildInviteAndDrawerPanels();
        }

        private void TrySwitchMode(CardGameMode mode)
        {
            if (_showRulesViewer || _showDisposedViewer || _showUnoSettings)
                return;

            var mgr = CardGameManager.Instance;
            if (mgr.GameInProgress || !mgr.IsLocalPlayerHost())
                return;

            _selectedHandCardIds.Clear();
            ResetSubViews();
            mgr.RequestSetGameMode(mode);
        }

        private void BuildWildColorModal()
        {
            const float modalW = 264f;
            const float modalH = 194f;
            _wildColorModal = new UIPanel();
            _wildColorModal.Width.Set(modalW, 0f);
            _wildColorModal.Height.Set(modalH, 0f);
            _wildColorModal.Left.Set((PanelWidth - modalW) * 0.5f, 0f);
            _wildColorModal.Top.Set(186f, 0f);
            _wildColorModal.BackgroundColor = new Color(22, 12, 16, 252);
            _wildColorModal.BorderColor = Color.Gold;
            _wildColorModal.SetPadding(0f);

            _wildModalPrompt = new UIText(CardGameLang.Get("UI.ChooseWildColorPrompt"), 0.86f)
            {
                HAlign = 0.5f,
                Top = { Pixels = 10f },
                TextColor = Color.Gold,
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _wildColorModal.Append(_wildModalPrompt);

            UnoColor[] gridColors = { UnoColor.Red, UnoColor.Blue, UnoColor.Yellow, UnoColor.Green };
            const float swatchW = 106f;
            const float swatchH = 62f;
            const float gap = 12f;
            float startX = (modalW - (swatchW * 2f + gap)) * 0.5f;
            float startY = 42f;

            for (int i = 0; i < 4; i++)
            {
                UnoColor col = gridColors[i];
                int colIdx = i % 2;
                int rowIdx = i / 2;

                var swatch = new UIUnoColorSwatchButton(col, () =>
                {
                    var mgr = CardGameManager.Instance;
                    int mySeat = mgr.GetLocalControlledSeat();
                    if (mgr.IsUnoMercy && mgr.UnoAwaitingRouletteColor && mgr.CurrentTurnSeat == mySeat)
                    {
                        mgr.RequestUnoRouletteColor(col);
                        SoundEngine.PlaySound(SoundID.Item1);
                        return;
                    }

                    if (_pendingWildCard.HasValue)
                    {
                        mgr.RequestPlayUnoCard(_pendingWildCard.Value, col);
                        _selectedHandCardIds.Clear();
                        _pendingWildCard = null;
                        SoundEngine.PlaySound(SoundID.Item1);
                    }
                });
                swatch.Left.Set(startX + colIdx * (swatchW + gap), 0f);
                swatch.Top.Set(startY + rowIdx * (swatchH + gap), 0f);
                swatch.Width.Set(swatchW, 0f);
                swatch.Height.Set(swatchH, 0f);
                _wildColorModal.Append(swatch);
            }
        }

        private void BuildSwapTargetModal()
        {
            const float modalW = 460f;
            const float modalH = 120f;
            _swapTargetModal = new UIPanel();
            _swapTargetModal.Width.Set(modalW, 0f);
            _swapTargetModal.Height.Set(modalH, 0f);
            _swapTargetModal.Left.Set((PanelWidth - modalW) * 0.5f, 0f);
            _swapTargetModal.Top.Set(210f, 0f);
            _swapTargetModal.BackgroundColor = new Color(26, 10, 14, 252);
            _swapTargetModal.BorderColor = Color.Gold;
            _swapTargetModal.SetPadding(0f);
        }
        private void BuildRouletteRevealPanel()
        {
            _rouletteRevealPanel = new UIPanel();
            _rouletteRevealPanel.Left.Set(SidePad, 0f);
            _rouletteRevealPanel.Top.Set(198f, 0f);
            _rouletteRevealPanel.Width.Set(CenterTableWidth, 0f);
            _rouletteRevealPanel.Height.Set(168f, 0f);
            _rouletteRevealPanel.BackgroundColor = new Color(24, 10, 14, 246);
            _rouletteRevealPanel.BorderColor = Color.Gold;
            _rouletteRevealPanel.SetPadding(0f);

            _rouletteRevealHeader = new UIText("", 0.9f)
            {
                HAlign = 0.5f,
                Top = { Pixels = 8f },
                TextColor = Color.Gold,
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _rouletteRevealPanel.Append(_rouletteRevealHeader);

            _rouletteCardsContainer = new UIElement();
            _rouletteCardsContainer.Left.Set(14f, 0f);
            _rouletteCardsContainer.Top.Set(36f, 0f);
            _rouletteCardsContainer.Width.Set(CenterTableWidth - 28f, 0f);
            _rouletteCardsContainer.Height.Set(124f, 0f);
            _rouletteRevealPanel.Append(_rouletteCardsContainer);
        }

        private void RefreshRouletteRevealUI()
        {
            var mgr = CardGameManager.Instance;
            _rouletteCardsContainer.RemoveAllChildren();

            Color targetCol = PlayingCard.GetUnoMercyColorTint(mgr.ActiveUnoColor);
            string colorName = CardGameLang.Get($"UnoColors.{mgr.ActiveUnoColor}").ToUpperInvariant();
            string actorName = mgr.Seats[mgr.CurrentTurnSeat].GetDisplayName(mgr.CurrentTurnSeat);

            _rouletteRevealPanel.BorderColor = mgr.UnoRouletteResolving ? Color.Gold : targetCol;
            _rouletteRevealHeader.TextColor = mgr.UnoRouletteResolving ? Color.Gold : Color.Lerp(targetCol, Color.White, 0.35f);
            _rouletteRevealHeader.SetText(CardGameLang.Get("UI.UnoRouletteRevealHeader", actorName, colorName, mgr.UnoRouletteRevealedCards.Count));

            var cards = mgr.UnoRouletteRevealedCards;
            if (cards.Count == 0)
                return;

            const float cardScale = 1.12f;
            float cardW = 56f * cardScale;
            float cardH = 80f * cardScale;
            float usableW = _rouletteCardsContainer.Width.Pixels - 16f;
            float maxStep = cardW + 10f;
            float step = cards.Count <= 1 ? 0f : Math.Min(maxStep, (usableW - cardW) / (cards.Count - 1));
            float totalW = cardW + (cards.Count - 1) * step;
            float startX = Math.Max(8f, (_rouletteCardsContainer.Width.Pixels - totalW) * 0.5f);
            float topY = Math.Max(8f, (_rouletteCardsContainer.Height.Pixels - cardH) * 0.5f + 4f);

            for (int i = 0; i < cards.Count; i++)
            {
                bool isNewest = i == cards.Count - 1;
                Vector2? spawn = isNewest ? new Vector2(140f, -20f) : null;
                var cardElem = new UICardElement(cards[i], interactive: false, scale: cardScale, spawnOffset: spawn);
                cardElem.Left.Set(startX + i * step, 0f);
                cardElem.Top.Set(topY, 0f);
                cardElem.IsSelected = isNewest && mgr.UnoRouletteResolving;
                _rouletteCardsContainer.Append(cardElem);
            }
        }
        private void RefreshSwapTargetModal(int mySeat)
        {
            var mgr = CardGameManager.Instance;
            var targets = Enumerable.Range(0, CardGameManager.MaxSeats)
                .Where(i => i != mySeat && mgr.Seats[i].IsActiveInRound)
                .ToList();

            string key = string.Join("|", targets.Select(i => $"{i}:{mgr.Seats[i].GetDisplayName(i)}:{mgr.Seats[i].Hand.Count}"));
            if (key == _lastSwapModalKey)
                return;

            _lastSwapModalKey = key;
            _swapTargetModal.RemoveAllChildren();

            var prompt = new UIText(CardGameLang.Get("UI.ChooseSwapTargetPrompt"), 0.88f)
            {
                HAlign = 0.5f,
                Top = { Pixels = 12f },
                TextColor = Color.Gold,
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _swapTargetModal.Append(prompt);

            if (targets.Count == 0)
                return;

            const float modalW = 460f;
            const float gap = 12f;
            float btnW = Math.Min(134f, (modalW - 32f - gap * (targets.Count - 1)) / targets.Count);
            float totalW = targets.Count * btnW + (targets.Count - 1) * gap;
            float startX = (modalW - totalW) * 0.5f;

            for (int i = 0; i < targets.Count; i++)
            {
                int seatIdx = targets[i];
                string label = $"{mgr.Seats[seatIdx].GetDisplayName(seatIdx)}\n({mgr.Seats[seatIdx].Hand.Count})";
                var btn = new ResponsiveButton(label, 0.78f, () =>
                {
                    if (_pendingSwapCard.HasValue)
                    {
                        PlayingCard card = _pendingSwapCard.Value;
                        _pendingSwapCard = null;
                        _selectedHandCardIds.Clear();
                        CardGameManager.Instance.RequestPlayUnoCard(card, card.MercyUnoCol, seatIdx);
                        SoundEngine.PlaySound(SoundID.Item4);
                    }
                })
                {
                    BaseColor = new Color(150, 36, 36, 245),
                    HoverColor = new Color(205, 58, 52, 255),
                    BaseBorderColor = Color.Gold
                };
                btn.SetBounds(startX + i * (btnW + gap), 46f, btnW, 56f);
                _swapTargetModal.Append(btn);
            }

            _swapTargetModal.Recalculate();
        }

        private void BuildInviteAndDrawerPanels()
        {
            _inviteBanner = new UIPanel();
            _inviteBanner.Width.Set(560f, 0f);
            _inviteBanner.Height.Set(170f, 0f);
            _inviteBanner.HAlign = 0.5f;
            _inviteBanner.VAlign = 0.35f;
            _inviteBanner.BackgroundColor = new Color(20, 30, 55, 250);
            _inviteBanner.BorderColor = Color.Gold;
            _inviteBanner.SetPadding(0f);


            _inviteText = new UIText("", 0.88f)
            {
                HAlign = 0.5f,
                Top = { Pixels = 18f },
                TextColor = Color.Gold,
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _inviteBanner.Append(_inviteText);

            _inviteBuyInText = new UIText("", 0.82f)
            {
                HAlign = 0.5f,
                Top = { Pixels = 50f },
                TextColor = Color.LightGoldenrodYellow,
                DynamicallyScaleDownToWidth = true,
                IgnoresMouseInteraction = true
            };
            _inviteBanner.Append(_inviteBuyInText);

            _acceptBtn = new ResponsiveButton(CardGameLang.Get("UI.AcceptButton"), 0.85f, () =>
            {
                if (!CardGameManager.Instance.TryRespondToInvite(true, out string err))
                {
                    _inviteBuyInText.SetText(err);
                    _inviteBuyInText.TextColor = Color.OrangeRed;
                    _acceptBtn.TriggerShake();
                }
            })
            {
                BaseColor = new Color(40, 140, 65),
                HoverColor = new Color(60, 185, 90)
            };
            _acceptBtn.SetBounds(90f, 98f, 175f, 44f);
            _inviteBanner.Append(_acceptBtn);

            _declineBtn = new ResponsiveButton(CardGameLang.Get("UI.DeclineButton"), 0.85f, () =>
            {
                CardGameManager.Instance.TryRespondToInvite(false, out _);
            })
            {
                BaseColor = new Color(150, 45, 45),
                HoverColor = new Color(195, 65, 65)
            };
            _declineBtn.SetBounds(295f, 98f, 175f, 44f);
            _inviteBanner.Append(_declineBtn);

            float drawerHeight = PanelHeight - BodyTop - 16f;
            _disposedDrawerPanel = new UIPanel();
            _disposedDrawerPanel.Width.Set(InnerWidth, 0f);
            _disposedDrawerPanel.Height.Set(drawerHeight, 0f);
            _disposedDrawerPanel.Left.Set(SidePad, 0f);
            _disposedDrawerPanel.Top.Set(BodyTop, 0f);
            _disposedDrawerPanel.BackgroundColor = new Color(16, 28, 24, 255);
            _disposedDrawerPanel.SetPadding(0f);

            _rulesDrawerPanel = new UIPanel();
            _rulesDrawerPanel.Width.Set(InnerWidth, 0f);
            _rulesDrawerPanel.Height.Set(drawerHeight, 0f);
            _rulesDrawerPanel.Left.Set(SidePad, 0f);
            _rulesDrawerPanel.Top.Set(BodyTop, 0f);
            _rulesDrawerPanel.BackgroundColor = new Color(16, 22, 34, 255);
            _rulesDrawerPanel.SetPadding(0f);

            _unoSettingsDrawerPanel = new UIPanel();
            _unoSettingsDrawerPanel.Width.Set(InnerWidth, 0f);
            _unoSettingsDrawerPanel.Height.Set(drawerHeight, 0f);
            _unoSettingsDrawerPanel.Left.Set(SidePad, 0f);
            _unoSettingsDrawerPanel.Top.Set(BodyTop, 0f);
            _unoSettingsDrawerPanel.BackgroundColor = new Color(24, 10, 14, 255);
            _unoSettingsDrawerPanel.SetPadding(0f);
        }

        private ResponsiveButton CreateBodyButton(string text, float left, float top, float width, float height, Action onPress)
        {
            var btn = new ResponsiveButton(text, 0.82f, onPress);
            btn.SetBounds(left, top, width, height);
            _tableBodyContainer.Append(btn);
            return btn;
        }

        private void OnPressPlayButton()
        {
            var mgr = CardGameManager.Instance;
            if (_pendingWildCard.HasValue || _pendingSwapCard.HasValue || mgr.UnoAwaitingRouletteColor || mgr.UnoRouletteDrawing)
                return;

            int mySeat = mgr.GetLocalControlledSeat();
            var cards = mySeat != -1
                ? mgr.Seats[mySeat].Hand.Where(c => _selectedHandCardIds.Contains(c.Id)).ToList()
                : new List<PlayingCard>();

            if (!mgr.ValidateLocalPlayAttempt(cards, out string error))
            {
                mgr.StatusMessage = error;
                _playBtn.TriggerShake();
                return;
            }

            if (mgr.CurrentMode == CardGameMode.Uno)
            {
                PlayingCard unoCard = cards[0];
                if (mgr.IsUnoMercy)
                {
                    if (unoCard.IsMercyWild)
                    {
                        if (unoCard.MercyUnoVal == MercyUnoValue.WildColorRoulette)
                        {
                            mgr.RequestPlayUnoCard(unoCard, UnoColor.Wild);
                            _selectedHandCardIds.Clear();
                            SoundEngine.PlaySound(SoundID.Item1);
                            return;
                        }

                        _pendingWildCard = unoCard;
                        foreach (var elem in _activeHandElements.Values)
                            elem.Interactive = false;
                        return;
                    }

                    if (mgr.MercyEnableZeroSeven && unoCard.MercyUnoVal == MercyUnoValue.Seven && mgr.Seats[mySeat].Hand.Count > 1)
                    {
                        int activeOpponents = Enumerable.Range(0, CardGameManager.MaxSeats)
                            .Count(i => i != mySeat && mgr.Seats[i].IsActiveInRound);

                        if (activeOpponents >= 2)
                        {
                            _pendingSwapCard = unoCard;
                            foreach (var elem in _activeHandElements.Values)
                                elem.Interactive = false;
                            return;
                        }
                    }

                    mgr.RequestPlayUnoCard(unoCard, unoCard.MercyUnoCol);
                    _selectedHandCardIds.Clear();
                    SoundEngine.PlaySound(SoundID.Item1);
                    return;
                }

                if (unoCard.IsUnoWild)
                {
                    _pendingWildCard = unoCard;
                    foreach (var elem in _activeHandElements.Values)
                        elem.Interactive = false;
                    return;
                }

                mgr.RequestPlayUnoCard(unoCard, unoCard.UnoCol);
                _selectedHandCardIds.Clear();
                SoundEngine.PlaySound(SoundID.Item1);
                return;
            }

            mgr.RequestPlayCards(cards);
            _selectedHandCardIds.Clear();
            SoundEngine.PlaySound(SoundID.Item1);
        }

        private void ApplyModeThemeAndLayout(CardGameMode mode, bool isMyTurn)
        {
            ModeTheme theme = ModeTheme.ForMode(mode);
            float eased = 1f - MathF.Pow(1f - _animProgress, 3f);

            _mainPanel.BackgroundColor = theme.MainBg * eased;
            _mainPanel.BorderColor = theme.AccentBorder;
            _topHeader.BackgroundColor = theme.HeaderBg;
            _modeBarPanel.BackgroundColor = theme.SubHeaderBg;
            _statusBox.BackgroundColor = theme.CenterBg;
            _statusBox.AccentColor = theme.AccentBorder;
            _statusBox.BorderColor = theme.AccentBorder * 0.75f;
            _centerTable.BackgroundColor = theme.CenterBg;
            _handPanel.BackgroundColor = theme.HandBg;
            _disposedDeckWidget.BackgroundColor = theme.CenterBg;

            var mgr = CardGameManager.Instance;
            bool isUno = mode == CardGameMode.Uno;

            if (isUno && mgr.GameInProgress && mgr.CenterPile.Count > 0)
            {
                Color activeCol = mgr.IsUnoMercy
                    ? PlayingCard.GetUnoMercyColorTint(mgr.ActiveUnoColor)
                    : PlayingCard.GetUnoColorTint(mgr.ActiveUnoColor);
                _centerTable.BorderColor = activeCol * 0.9f;
            }
            else
            {
                _centerTable.BorderColor = theme.AccentBorder * 0.55f;
            }

            if (isMyTurn)
            {
                float pulse = 0.5f + 0.5f * MathF.Sin((float)Main.timeForVisualEffects * 0.1f);
                _handPanel.BorderColor = Color.Lerp(Color.Gold, Color.LightYellow, pulse);
                _handHeader.TextColor = Color.Gold;
            }
            else
            {
                _handPanel.BorderColor = theme.AccentBorder * 0.55f;
                _handHeader.TextColor = Color.White;
            }

            float seatHeight = isUno ? 120f : 104f;
            float centerTop = isUno ? 200f : 158f;
            float centerHeight = isUno ? 164f : 206f;
            float pileTop = isUno ? 42f : 34f;

            for (int i = 0; i < CardGameManager.MaxSeats; i++)
                _seatPanels[i].Height.Set(seatHeight, 0f);

            _centerTable.Top.Set(centerTop, 0f);
            _centerTable.Height.Set(centerHeight, 0f);
            _unoCenterHud.Height.Set(centerHeight, 0f);
            _pileContainer.Top.Set(pileTop, 0f);
            _pileContainer.Height.Set(centerHeight - pileTop - 6f, 0f);

            if (isUno)
            {
                _pileComboText.Remove();
                if (_unoCenterHud.Parent == null)
                {
                    _centerTable.Append(_unoCenterHud);
                    _pileContainer.Remove();
                    _centerTable.Append(_pileContainer);
                }
            }
            else
            {
                _unoCenterHud.Remove();
                if (_pileComboText.Parent == null)
                    _centerTable.Append(_pileComboText);
            }

            _disposedDeckWidget.Top.Set(centerTop, 0f);
            _disposedDeckWidget.Height.Set(centerHeight, 0f);
        }

        private void RebuildModals()
        {
            _disposedDrawerPanel.Remove();
            _rulesDrawerPanel.Remove();
            _unoSettingsDrawerPanel.Remove();

            var mgr = CardGameManager.Instance;
            float drawerHeight = PanelHeight - BodyTop - 16f;

            if (_showDisposedViewer)
            {
                _tableBodyContainer.Remove();
                _disposedDrawerPanel.RemoveAllChildren();
                ModeTheme theme = ModeTheme.ForMode(mgr.CurrentMode);
                _disposedDrawerPanel.BackgroundColor = new Color(theme.MainBg.R, theme.MainBg.G, theme.MainBg.B, 255);
                _disposedDrawerPanel.BorderColor = theme.AccentBorder;

                var header = new UIText(CardGameLang.Get("UI.DisposedModalHeader", mgr.DisposedPile.Count), 0.92f)
                {
                    Left = { Pixels = 18f },
                    Top = { Pixels = 12f },
                    TextColor = Color.Gold
                };
                _disposedDrawerPanel.Append(header);

                var closeBtn = new ResponsiveButton(CardGameLang.Get("UI.CloseViewerButton"), 0.82f, () =>
                {
                    _showDisposedViewer = false;
                    RebuildModals();
                });
                closeBtn.SetBounds(InnerWidth - 172f, 8f, 158f, 34f);
                _disposedDrawerPanel.Append(closeBtn);

                if (mgr.DisposedPile.Count == 0)
                {
                    var emptyLabel = new UIText(CardGameLang.Get("UI.DisposedModalEmpty"), 0.9f)
                    {
                        HAlign = 0.5f,
                        VAlign = 0.5f,
                        TextColor = Color.LightGray
                    };
                    _disposedDrawerPanel.Append(emptyLabel);
                }
                else
                {
                    float listWidth = InnerWidth - 46f;
                    float listHeight = drawerHeight - 64f;

                    var scrollList = new UIList();
                    scrollList.Left.Set(14f, 0f);
                    scrollList.Top.Set(52f, 0f);
                    scrollList.Width.Set(listWidth, 0f);
                    scrollList.Height.Set(listHeight, 0f);
                    scrollList.ListPadding = 12f;
                    scrollList.ManualSortMethod = _ => { };
                    _disposedDrawerPanel.Append(scrollList);

                    var scrollbar = new UIScrollbar();
                    scrollbar.Left.Set(InnerWidth - 26f, 0f);
                    scrollbar.Top.Set(52f, 0f);
                    scrollbar.Height.Set(listHeight, 0f);
                    scrollbar.SetView(100f, 1000f);
                    _disposedDrawerPanel.Append(scrollbar);
                    scrollList.SetScrollbar(scrollbar);

                    const int cols = 13;
                    const float cardScale = 1.05f;
                    const float cellStep = 78f;
                    int totalRows = (mgr.DisposedPile.Count + cols - 1) / cols;

                    for (int row = 0; row < totalRows; row++)
                    {
                        var rowElem = new UIElement();
                        rowElem.Width.Set(listWidth - 6f, 0f);
                        rowElem.Height.Set(96f, 0f);

                        int startIdx = row * cols;
                        int endIdx = Math.Min(startIdx + cols, mgr.DisposedPile.Count);
                        for (int idx = startIdx; idx < endIdx; idx++)
                        {
                            int col = idx - startIdx;
                            var cardElem = new UICardElement(mgr.DisposedPile[idx], interactive: false, scale: cardScale);
                            cardElem.Left.Set(6f + col * cellStep, 0f);
                            cardElem.Top.Set(6f, 0f);
                            rowElem.Append(cardElem);
                        }

                        scrollList.Add(rowElem);
                    }
                }

                _mainPanel.Append(_disposedDrawerPanel);
                _mainPanel.Recalculate();
                return;
            }

            if (_showRulesViewer)
            {
                _tableBodyContainer.Remove();
                _rulesDrawerPanel.RemoveAllChildren();
                ModeTheme theme = ModeTheme.ForMode(mgr.CurrentMode);
                _rulesDrawerPanel.BackgroundColor = new Color(theme.MainBg.R, theme.MainBg.G, theme.MainBg.B, 255);
                _rulesDrawerPanel.BorderColor = theme.AccentBorder;

                string modeName = mgr.CurrentMode switch
                {
                    CardGameMode.Uno => CardGameLang.Get(mgr.IsUnoMercy ? "UI.TabUnoMercy" : "UI.TabUno"),
                    CardGameMode.TexasHoldEm => CardGameLang.Get("UI.TabHoldEm"),
                    _ => CardGameLang.Get("UI.TabPresident")
                };

                var header = new UIText(CardGameLang.Get("UI.RulesModalHeader", modeName), 0.94f)
                {
                    Left = { Pixels = 18f },
                    Top = { Pixels = 12f },
                    TextColor = Color.Gold
                };
                _rulesDrawerPanel.Append(header);

                var closeBtn = new ResponsiveButton(CardGameLang.Get("UI.CloseViewerButton"), 0.82f, () =>
                {
                    _showRulesViewer = false;
                    RebuildModals();
                });
                closeBtn.SetBounds(InnerWidth - 172f, 8f, 158f, 34f);
                _rulesDrawerPanel.Append(closeBtn);

                float listWidth = InnerWidth - 46f;
                float listHeight = drawerHeight - 64f;

                var rulesList = new UIList();
                rulesList.Left.Set(14f, 0f);
                rulesList.Top.Set(52f, 0f);
                rulesList.Width.Set(listWidth, 0f);
                rulesList.Height.Set(listHeight, 0f);
                rulesList.ListPadding = 10f;
                rulesList.ManualSortMethod = _ => { };
                _rulesDrawerPanel.Append(rulesList);

                var scrollbar = new UIScrollbar();
                scrollbar.Left.Set(InnerWidth - 26f, 0f);
                scrollbar.Top.Set(52f, 0f);
                scrollbar.Height.Set(listHeight, 0f);
                scrollbar.SetView(100f, 1000f);
                _rulesDrawerPanel.Append(scrollbar);
                rulesList.SetScrollbar(scrollbar);

                float rowW = listWidth - 6f;
                const float rowH = 114f;

                if (mgr.CurrentMode == CardGameMode.President)
                {
                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.President.GoalTitle"),
                        CardGameLang.Get("Rules.President.GoalDesc"),
                        theme.AccentBorder, rowW, rowH,
                        new PlayingCard(CardRank.Three, CardSuit.Spade),
                        new PlayingCard(CardRank.Three, CardSuit.Club),
                        new PlayingCard(CardRank.Three, CardSuit.Diamond),
                        new PlayingCard(CardRank.Ace, CardSuit.Heart),
                        new PlayingCard(CardRank.Two, CardSuit.Heart)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.President.CombosTitle"),
                        CardGameLang.Get("Rules.President.CombosDesc"),
                        new Color(95, 195, 145), rowW, rowH,
                        new PlayingCard(CardRank.Five, CardSuit.Spade),
                        new PlayingCard(CardRank.Five, CardSuit.Heart),
                        new PlayingCard(CardRank.Seven, CardSuit.Club),
                        new PlayingCard(CardRank.Eight, CardSuit.Diamond),
                        new PlayingCard(CardRank.Nine, CardSuit.Heart)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.President.BombsTitle"),
                        CardGameLang.Get("Rules.President.BombsDesc"),
                        Color.Gold, rowW, rowH,
                        new PlayingCard(CardRank.King, CardSuit.Spade),
                        new PlayingCard(CardRank.King, CardSuit.Club),
                        new PlayingCard(CardRank.King, CardSuit.Diamond),
                        new PlayingCard(CardRank.King, CardSuit.Heart)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.President.PenaltyTitle"),
                        CardGameLang.Get("Rules.President.PenaltyDesc"),
                        new Color(225, 95, 75), rowW, rowH,
                        new PlayingCard(CardRank.Two, CardSuit.Spade),
                        new PlayingCard(CardRank.Two, CardSuit.Heart)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.President.HardModeTitle"),
                        CardGameLang.Get("Rules.President.HardModeDesc"),
                        new Color(240, 145, 55), rowW, rowH,
                        new PlayingCard(CardRank.Nine, CardSuit.Diamond),
                        new PlayingCard(CardRank.Nine, CardSuit.Heart),
                        new PlayingCard(CardRank.Four, CardSuit.Spade),
                        new PlayingCard(CardRank.Five, CardSuit.Spade),
                        new PlayingCard(CardRank.Six, CardSuit.Spade)));
                }
                else if (mgr.CurrentMode == CardGameMode.TexasHoldEm)
                {
                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.HoldEm.GoalTitle"),
                        CardGameLang.Get("Rules.HoldEm.GoalDesc"),
                        theme.AccentBorder, rowW, rowH,
                        new PlayingCard(CardRank.Ten, CardSuit.Spade),
                        new PlayingCard(CardRank.Jack, CardSuit.Spade),
                        new PlayingCard(CardRank.Queen, CardSuit.Spade),
                        new PlayingCard(CardRank.King, CardSuit.Spade),
                        new PlayingCard(CardRank.Ace, CardSuit.Spade)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.HoldEm.BettingTitle"),
                        CardGameLang.Get("Rules.HoldEm.BettingDesc"),
                        new Color(95, 185, 240), rowW, rowH,
                        new PlayingCard(CardRank.Ace, CardSuit.Heart),
                        new PlayingCard(CardRank.Ace, CardSuit.Diamond)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.HoldEm.RankingsTitle"),
                        CardGameLang.Get("Rules.HoldEm.RankingsDesc"),
                        Color.Gold, rowW, rowH,
                        new PlayingCard(CardRank.King, CardSuit.Spade),
                        new PlayingCard(CardRank.King, CardSuit.Heart),
                        new PlayingCard(CardRank.King, CardSuit.Diamond),
                        new PlayingCard(CardRank.Ace, CardSuit.Club),
                        new PlayingCard(CardRank.Ace, CardSuit.Spade)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.HoldEm.StackTitle"),
                        CardGameLang.Get("Rules.HoldEm.StackDesc"),
                        new Color(165, 115, 230), rowW, rowH,
                        new PlayingCard(CardRank.Ace, CardSuit.Spade),
                        new PlayingCard(CardRank.Ace, CardSuit.Club),
                        new PlayingCard(CardRank.Ace, CardSuit.Diamond),
                        new PlayingCard(CardRank.Ace, CardSuit.Heart)));
                }
                else if (mgr.IsUnoMercy)
                {
                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.UnoMercy.StackMercyTitle"),
                        CardGameLang.Get("Rules.UnoMercy.StackMercyDesc"),
                        new Color(230, 55, 45), rowW, rowH,
                        PlayingCard.CreateMercyUno(UnoColor.Red, MercyUnoValue.DrawTwo),
                        PlayingCard.CreateMercyUno(UnoColor.Blue, MercyUnoValue.DrawFour),
                        PlayingCard.CreateMercyUno(UnoColor.Wild, MercyUnoValue.WildDrawSix),
                        PlayingCard.CreateMercyUno(UnoColor.Wild, MercyUnoValue.WildDrawTen)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.UnoMercy.SwapPassTitle"),
                        CardGameLang.Get("Rules.UnoMercy.SwapPassDesc"),
                        new Color(240, 175, 40), rowW, rowH,
                        PlayingCard.CreateMercyUno(UnoColor.Blue, MercyUnoValue.Seven),
                        PlayingCard.CreateMercyUno(UnoColor.Green, MercyUnoValue.Zero)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.UnoMercy.ActionTitle"),
                        CardGameLang.Get("Rules.UnoMercy.ActionDesc"),
                        new Color(65, 185, 95), rowW, rowH,
                        PlayingCard.CreateMercyUno(UnoColor.Yellow, MercyUnoValue.DrawFour),
                        PlayingCard.CreateMercyUno(UnoColor.Red, MercyUnoValue.DiscardAll),
                        PlayingCard.CreateMercyUno(UnoColor.Green, MercyUnoValue.SkipEveryone)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.UnoMercy.WildDrawTitle"),
                        CardGameLang.Get("Rules.UnoMercy.WildDrawDesc"),
                        new Color(235, 95, 40), rowW, rowH,
                        PlayingCard.CreateMercyUno(UnoColor.Wild, MercyUnoValue.WildReverseDrawFour),
                        PlayingCard.CreateMercyUno(UnoColor.Wild, MercyUnoValue.WildDrawSix),
                        PlayingCard.CreateMercyUno(UnoColor.Wild, MercyUnoValue.WildDrawTen)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.UnoMercy.RouletteTitle"),
                        CardGameLang.Get("Rules.UnoMercy.RouletteDesc"),
                        Color.Gold, rowW, rowH,
                        PlayingCard.CreateMercyUno(UnoColor.Wild, MercyUnoValue.WildColorRoulette)));
                }
                else
                {
                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.Uno.GoalTitle"),
                        CardGameLang.Get("Rules.Uno.GoalDesc"),
                        PlayingCard.GetUnoColorTint(UnoColor.Red), rowW, rowH,
                        PlayingCard.CreateUno(UnoColor.Red, UnoValue.Seven),
                        PlayingCard.CreateUno(UnoColor.Red, UnoValue.Four),
                        PlayingCard.CreateUno(UnoColor.Blue, UnoValue.Seven)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.Uno.ActionTitle"),
                        CardGameLang.Get("Rules.Uno.ActionDesc"),
                        PlayingCard.GetUnoColorTint(UnoColor.Yellow), rowW, rowH,
                        PlayingCard.CreateUno(UnoColor.Green, UnoValue.Skip),
                        PlayingCard.CreateUno(UnoColor.Blue, UnoValue.Reverse),
                        PlayingCard.CreateUno(UnoColor.Yellow, UnoValue.DrawTwo)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.Uno.WildTitle"),
                        CardGameLang.Get("Rules.Uno.WildDesc"),
                        PlayingCard.GetUnoColorTint(UnoColor.Blue), rowW, rowH,
                        PlayingCard.CreateUno(UnoColor.Wild, UnoValue.Wild),
                        PlayingCard.CreateUno(UnoColor.Wild, UnoValue.WildDrawFour)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.Uno.CallUnoTitle"),
                        CardGameLang.Get("Rules.Uno.CallUnoDesc"),
                        new Color(235, 135, 35), rowW, rowH,
                        PlayingCard.CreateUno(UnoColor.Red, UnoValue.One)));

                    rulesList.Add(new UIRulesRowElement(
                        CardGameLang.Get("Rules.Uno.FunModeTitle"),
                        CardGameLang.Get("Rules.Uno.FunModeDesc"),
                        Color.Gold, rowW, rowH,
                        PlayingCard.CreateUno(UnoColor.Red, UnoValue.DrawTwo),
                        PlayingCard.CreateUno(UnoColor.Green, UnoValue.DrawTwo),
                        PlayingCard.CreateUno(UnoColor.Wild, UnoValue.WildDrawFour)));
                }

                _mainPanel.Append(_rulesDrawerPanel);
                _mainPanel.Recalculate();
                return;
            }

            if (_showUnoSettings && mgr.CurrentMode == CardGameMode.Uno)
            {
                _tableBodyContainer.Remove();
                _unoSettingsDrawerPanel.RemoveAllChildren();
                ModeTheme theme = ModeTheme.ForMode(mgr.CurrentMode);
                _unoSettingsDrawerPanel.BackgroundColor = new Color(theme.MainBg.R, theme.MainBg.G, theme.MainBg.B, 255);
                _unoSettingsDrawerPanel.BorderColor = theme.AccentBorder;

                string modeName = CardGameLang.Get(mgr.IsUnoMercy ? "UI.TabUnoMercy" : "UI.TabUno");
                var header = new UIText(CardGameLang.Get("UI.UnoSettingsHeader", modeName), 0.94f)
                {
                    Left = { Pixels = 18f },
                    Top = { Pixels = 12f },
                    TextColor = Color.Gold
                };
                _unoSettingsDrawerPanel.Append(header);

                var closeBtn = new ResponsiveButton(CardGameLang.Get("UI.CloseViewerButton"), 0.82f, () =>
                {
                    _showUnoSettings = false;
                    RebuildModals();
                });
                closeBtn.SetBounds(InnerWidth - 172f, 8f, 158f, 34f);
                _unoSettingsDrawerPanel.Append(closeBtn);

                float listWidth = InnerWidth - 46f;
                float listHeight = drawerHeight - 64f;

                var settingsList = new UIList();
                settingsList.Left.Set(14f, 0f);
                settingsList.Top.Set(52f, 0f);
                settingsList.Width.Set(listWidth, 0f);
                settingsList.Height.Set(listHeight, 0f);
                settingsList.ListPadding = 10f;
                settingsList.ManualSortMethod = _ => { };
                _unoSettingsDrawerPanel.Append(settingsList);

                var scrollbar = new UIScrollbar();
                scrollbar.Left.Set(InnerWidth - 26f, 0f);
                scrollbar.Top.Set(52f, 0f);
                scrollbar.Height.Set(listHeight, 0f);
                scrollbar.SetView(100f, 1000f);
                _unoSettingsDrawerPanel.Append(scrollbar);
                settingsList.SetScrollbar(scrollbar);

                bool canEdit = mgr.IsLocalPlayerHost() && !mgr.GameInProgress;
                float rowW = listWidth - 6f;
                const float rowH = 98f;

                void AddSetting(string titleKey, string descKey, Color accent, bool isOn, byte idx)
                {
                    settingsList.Add(new UIMercySettingRowElement(
                        CardGameLang.Get(titleKey),
                        CardGameLang.Get(descKey),
                        accent,
                        rowW, rowH,
                        isOn,
                        canEdit,
                        () =>
                        {
                            CardGameManager.Instance.RequestToggleUnoSetting(idx);
                            RebuildModals();
                        }));
                }

                if (mgr.IsUnoMercy)
                {
                    AddSetting("MercySettings.ZeroSevenTitle", "MercySettings.ZeroSevenDesc", new Color(240, 175, 40), mgr.MercyEnableZeroSeven, 2);
                    AddSetting("MercySettings.LowerStackTitle", "MercySettings.LowerStackDesc", new Color(235, 95, 40), mgr.MercyAllowLowerStacking, 3);
                    AddSetting("MercySettings.MercyKillTitle", "MercySettings.MercyKillDesc", new Color(230, 55, 45), mgr.MercyEnableKnockout, 4);
                }
                else
                {
                    AddSetting("UnoSettings.AllowStackingTitle", "UnoSettings.AllowStackingDesc", new Color(235, 130, 35), mgr.UnoAllowStacking, 0);
                    AddSetting("UnoSettings.AllowLowerStackingTitle", "UnoSettings.AllowLowerStackingDesc", new Color(235, 85, 45), mgr.UnoAllowLowerStacking, 1);
                }

                AddSetting("UnoSettings.FalseCallPenaltyTitle", "UnoSettings.FalseCallPenaltyDesc", new Color(210, 75, 95), mgr.UnoFalseCallPenalty, 5);
                AddSetting("UnoSettings.FalseCallCapTitle", "UnoSettings.FalseCallCapDesc", new Color(175, 110, 225), mgr.UnoFalseCallCap, 6);

                _mainPanel.Append(_unoSettingsDrawerPanel);
                _mainPanel.Recalculate();
                return;
            }

            if (_tableBodyContainer.Parent == null)
                _mainPanel.Append(_tableBodyContainer);
            _mainPanel.Recalculate();
        }
        private void LayoutActionBar(bool canHostConfigure, bool isPresident, bool isHoldEm, bool isUno, int mySeat)
        {
            var mgr = CardGameManager.Instance;

            float leftX = SidePad;
            const float gap = 8f;

            void PlaceLeft(ResponsiveButton btn, bool show)
            {
                if (show)
                {
                    btn.SetX(leftX);
                    leftX += btn.Width.Pixels + gap;
                    if (btn.Parent == null) _tableBodyContainer.Append(btn);
                }
                else
                {
                    btn.Remove();
                }
            }

            PlaceLeft(_testBotBtn, canHostConfigure);
            PlaceLeft(_houseModeBtn, canHostConfigure && isHoldEm);
            PlaceLeft(_hardModeBtn, canHostConfigure && isPresident);
            PlaceLeft(_unoFunModeBtn, canHostConfigure && isUno);
            PlaceLeft(_unoSettingsBtn, canHostConfigure && isUno);
            PlaceLeft(_betBtn, canHostConfigure);
            PlaceLeft(_dealCardsBtn, canHostConfigure);

            float rightX = PanelWidth - SidePad;

            void PlaceRight(ResponsiveButton btn, bool show)
            {
                if (show)
                {
                    rightX -= btn.Width.Pixels;
                    btn.SetX(rightX);
                    rightX -= gap;
                    if (btn.Parent == null) _tableBodyContainer.Append(btn);
                }
                else
                {
                    btn.Remove();
                }
            }

            bool canForfeit = mgr.GameInProgress && mySeat >= 0 && mgr.Seats[mySeat].IsActiveInRound;
            bool showSelfUno = isUno && mgr.GameInProgress && mySeat >= 0 && mgr.Seats[mySeat].IsActiveInRound;

            PlaceRight(_forfeitBtn, canForfeit);

            if (isHoldEm)
            {
                _playBtn.Remove();
                _passBtn.Remove();
                _selfUnoBtn.Remove();

                PlaceRight(_holdEmAllInBtn, mgr.GameInProgress);
                PlaceRight(_holdEmRaiseBtn, mgr.GameInProgress);
                PlaceRight(_holdEmCheckCallBtn, mgr.GameInProgress);
            }
            else
            {
                _holdEmAllInBtn.Remove();
                _holdEmRaiseBtn.Remove();
                _holdEmCheckCallBtn.Remove();

                PlaceRight(_selfUnoBtn, showSelfUno);
                PlaceRight(_passBtn, mgr.GameInProgress);
                PlaceRight(_playBtn, mgr.GameInProgress);
            }
        }
        public override void Update(GameTime gameTime)
        {
            SyncActiveViewMode();
            base.Update(gameTime);

            var mgr = CardGameManager.Instance;
            if (mgr.HasPendingInvite)
            {
                if (_inviteBanner.ContainsPoint(Main.MouseScreen))
                    Main.LocalPlayer.mouseInterface = true;
                return;
            }

            if (_wasGameInProgress && !mgr.GameInProgress)
            {
                _selectedHandCardIds.Clear();
                _pendingWildCard = null;
                _pendingSwapCard = null;
                _lastSwapModalKey = "";
                _activeHandElements.Clear();
            }
            _wasGameInProgress = mgr.GameInProgress;

            if (_mainPanel.ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;

            if (!Main.mouseLeft || mgr.GameInProgress)
                _isDragging = false;

            if (_isDragging)
            {
                _basePanelPos.X = Math.Clamp(Main.mouseX - _dragOffset.X, 8f, Math.Max(8f, Main.screenWidth - PanelWidth - 8f));
                _basePanelPos.Y = Math.Clamp(Main.mouseY - _dragOffset.Y, 8f, Math.Max(8f, Main.screenHeight - PanelHeight - 8f));
                SetAnimationProgress(_animProgress);
            }

            int mySeat = mgr.GetLocalControlledSeat();
            int myStack = mySeat >= 0 ? mgr.Seats[mySeat].StackCopper : 0;
            bool isMyTurn = mgr.GameInProgress && mySeat >= 0 && mgr.CurrentTurnSeat == mySeat;

            ApplyModeThemeAndLayout(mgr.CurrentMode, isMyTurn);

            bool isPresident = mgr.CurrentMode == CardGameMode.President;
            bool isHoldEm = mgr.CurrentMode == CardGameMode.TexasHoldEm;
            bool isUno = mgr.CurrentMode == CardGameMode.Uno;

            if (_showUnoSettings && (!isUno || mgr.GameInProgress))
            {
                _showUnoSettings = false;
                RebuildModals();
            }

            int settingsMask = (mgr.UnoAllowStacking ? 1 : 0)
                | (mgr.UnoAllowLowerStacking ? 2 : 0)
                | (mgr.MercyEnableZeroSeven ? 4 : 0)
                | (mgr.MercyAllowLowerStacking ? 8 : 0)
                | (mgr.MercyEnableKnockout ? 16 : 0)
                | (mgr.UnoFalseCallPenalty ? 32 : 0)
                | (mgr.UnoFalseCallCap ? 64 : 0);
            if (settingsMask != _lastUnoSettingsMask)
            {
                _lastUnoSettingsMask = settingsMask;
                if (_showUnoSettings)
                    RebuildModals();
            }

            bool isHost = mgr.IsLocalPlayerHost();
            bool anyModalOpen = _showDisposedViewer || _showRulesViewer || _showUnoSettings;
            bool canHostConfigure = isHost && !mgr.GameInProgress && !anyModalOpen;

            _tabUnoBtn.SetText(CardGameLang.Get(mgr.IsUnoMercy ? "UI.TabUnoMercy" : "UI.TabUno"));
            StyleModeTab(_tabPresidentBtn, isPresident, new Color(40, 125, 75, 250), !canHostConfigure);
            StyleModeTab(_tabHoldEmBtn, isHoldEm, new Color(40, 85, 155, 250), !canHostConfigure);
            StyleModeTab(_tabUnoBtn, isUno, mgr.IsUnoMercy ? new Color(165, 22, 22, 250) : new Color(175, 45, 45, 250), !canHostConfigure);

            _rulesBtn.BaseColor = _showRulesViewer ? new Color(185, 130, 25, 250) : new Color(45, 95, 145, 245);
            if (_rulesBtn.IsMouseHovering)
                Main.instance.MouseText(CardGameLang.Get("UI.RulesButtonTooltip"));

            int seatedCount = mgr.Seats.Count(s => s.Type != SeatType.Closed);
            int displayPot = mgr.GameInProgress ? mgr.TotalPotCopper : mgr.BetAmountCopper * Math.Max(2, seatedCount);

            if (anyModalOpen)
            {
                _tableBodyContainer.Remove();
            }
            else if (_tableBodyContainer.Parent == null)
            {
                _mainPanel.Append(_tableBodyContainer);
            }

            string baseTitle = CardGameLang.Get(mgr.GameInProgress ? "UI.TitleLocked" : "UI.TitleDraggable");
            string modeTag = "";
            if (isPresident && mgr.HardMode)
                modeTag = $" {CardGameLang.Get("UI.HardModeTag")}";
            else if (isUno && mgr.IsUnoMercy)
                modeTag = $" {CardGameLang.Get("UI.UnoMercyTag")}";
            else if (isUno && mgr.UnoAllowStacking)
                modeTag = $" {CardGameLang.Get("UI.UnoStackingTag")}";

            _titleText.SetText(baseTitle);
            _titleText.TextColor = (isUno && mgr.IsUnoMercy)
                ? new Color(255, 110, 85)
                : (!string.IsNullOrEmpty(modeTag) ? new Color(255, 190, 95) : Color.White);

            _potInfoText.SetText(!isHoldEm
                ? CardGameLang.Get("UI.PotHeaderSimple",
                    CardGameLang.FormatCoins(mgr.BetAmountCopper),
                    CardGameLang.FormatCoins(displayPot))
                : CardGameLang.Get("UI.PotHeaderInfo",
                    CardGameLang.FormatCoins(mgr.BetAmountCopper),
                    CardGameLang.FormatCoins(displayPot),
                    CardGameLang.FormatCoins(myStack)));

            _statusBox.Text = mgr.StatusMessage;

            if (mgr.DisposedPile.Count != _lastDisposedCount)
            {
                if (!anyModalOpen && mgr.DisposedPile.Count > _lastDisposedCount)
                {
                    int added = Math.Min(4, mgr.DisposedPile.Count - _lastDisposedCount);
                    float flyY = _centerTable.Top.Pixels + _centerTable.Height.Pixels * 0.5f;
                    for (int i = 0; i < added; i++)
                    {
                        var fly = new FlyingCardBackElement(
                            new Vector2(420f + i * 25f, flyY),
                            new Vector2(PanelWidth - SidePad - DisposedWidth * 0.5f, flyY));
                        _tableBodyContainer.Append(fly);
                        _flyingDiscards.Add(fly);
                    }
                }

                _lastDisposedCount = mgr.DisposedPile.Count;
                if (_showDisposedViewer)
                    RebuildModals();
            }

            bool modeChanged = mgr.CurrentMode != _lastRenderedMode || (isUno && mgr.ActiveUnoVariant != _lastRenderedUnoVariant);
            _lastRenderedMode = mgr.CurrentMode;
            _lastRenderedUnoVariant = mgr.ActiveUnoVariant;
            if (modeChanged)
            {
                _selectedHandCardIds.Clear();
                if (anyModalOpen)
                    RebuildModals();
            }

            var currentPileIds = mgr.CenterPile.Select(c => c.Id).ToList();
            if (modeChanged || !currentPileIds.SequenceEqual(_lastRenderedPile))
            {
                _lastRenderedPile = currentPileIds;
                RefreshPileUI(mgr.CenterPile, mgr.LastPlaySeat, mySeat);
            }

            var myHand = mySeat >= 0 ? mgr.Seats[mySeat].Hand : new List<PlayingCard>();
            var currentHandIds = myHand.Select(c => c.Id).ToList();
            if (modeChanged)
                _activeHandElements.Clear();

            if (modeChanged || !currentHandIds.SequenceEqual(_lastRenderedHand))
            {
                _lastRenderedHand = currentHandIds;
                RefreshHandUI(myHand);
            }

            if (anyModalOpen)
                return;

            LayoutActionBar(canHostConfigure, isPresident, isHoldEm, isUno, mySeat);

            if (canHostConfigure)
            {
                _hardModeBtn.SetText(CardGameLang.Get(mgr.HardMode ? "UI.HardModeOnButton" : "UI.HardModeOffButton"));
                _hardModeBtn.BaseColor = mgr.HardMode ? new Color(170, 55, 25, 245) : new Color(45, 75, 115, 240);
                _hardModeBtn.HoverColor = mgr.HardMode ? new Color(215, 80, 40, 255) : new Color(75, 115, 170, 255);
                _hardModeBtn.BaseBorderColor = mgr.HardMode ? Color.Gold : new Color(20, 30, 45);

                _unoFunModeBtn.SetText(GetUnoVariantButtonLabel(mgr.ActiveUnoVariant));
                if (mgr.IsUnoMercy)
                {
                    _unoFunModeBtn.BaseColor = new Color(160, 18, 22, 250);
                    _unoFunModeBtn.HoverColor = new Color(215, 36, 36, 255);
                    _unoFunModeBtn.BaseBorderColor = new Color(255, 190, 45);
                }
                else
                {
                    _unoFunModeBtn.BaseColor = new Color(68, 42, 72, 240);
                    _unoFunModeBtn.HoverColor = new Color(102, 62, 110, 255);
                    _unoFunModeBtn.BaseBorderColor = new Color(20, 30, 45);
                }
                if (_unoFunModeBtn.IsMouseHovering)
                    Main.instance.MouseText(CardGameLang.Get("UI.UnoVariantTooltip"));
                if (_unoSettingsBtn.IsMouseHovering)
                    Main.instance.MouseText(CardGameLang.Get("UI.UnoSettingsTooltip"));

                _betBtn.SetText(CardGameLang.Get("UI.BetButton", CardGameLang.FormatCoins(mgr.BetAmountCopper)));
                if (_betBtn.IsMouseHovering)
                {
                    Main.instance.MouseText(CardGameLang.Get("UI.BetButtonTooltip",
                        CardGameLang.FormatCoins(mgr.BetAmountCopper),
                        CardGameLang.FormatCoins(displayPot)));
                }
            }

            if (!isUno || !mgr.GameInProgress || mgr.CurrentTurnSeat != mySeat)
            {
                _pendingWildCard = null;
                _pendingSwapCard = null;
            }
            bool isMyRoulettePick = isUno && mgr.IsUnoMercy && mgr.GameInProgress && mgr.UnoAwaitingRouletteColor && isMyTurn;
            bool isMyRouletteDraw = isUno && mgr.IsUnoMercy && mgr.GameInProgress && mgr.UnoRouletteDrawing && isMyTurn;
            bool isMySwapPick = isUno && mgr.IsUnoMercy && mgr.GameInProgress && _pendingSwapCard.HasValue && isMyTurn;
            bool waitingOnChoice = _pendingWildCard.HasValue || isMyRoulettePick || isMySwapPick || (isUno && (mgr.UnoAwaitingRouletteColor || mgr.UnoRouletteDrawing));

            bool handCanInteract = !isHoldEm && !waitingOnChoice;
            foreach (var elem in _activeHandElements.Values)
                elem.Interactive = handCanInteract;
            if (isPresident)
            {
                _passBtn.SetText(CardGameLang.Get("UI.PassTurnButton"));
            }
            else if (isHoldEm)
            {
                if (mySeat >= 0)
                {
                    int toCall = Math.Max(0, mgr.CurrentStreetHighBetCopper - mgr.Seats[mySeat].CurrentStreetBetCopper);
                    _holdEmCheckCallBtn.SetText(toCall > 0
                        ? CardGameLang.Get("UI.CallButton", CardGameLang.FormatCoins(Math.Min(myStack, toCall)))
                        : CardGameLang.Get("UI.CheckButton"));
                    _holdEmRaiseBtn.SetText(CardGameLang.Get("UI.RaiseButton", CardGameLang.FormatCoins(mgr.GetRaiseStepCopper())));
                }
                _holdEmCheckCallBtn.IsDisabled = !isMyTurn;
                _holdEmRaiseBtn.IsDisabled = !isMyTurn;
                _holdEmAllInBtn.IsDisabled = !isMyTurn;
            }
            else
            {
                _playBtn.SetText(CardGameLang.Get("UI.PlayCardButton"));
                bool hasStackPenalty = (mgr.UnoAllowStacking || mgr.IsUnoMercy) && mgr.UnoPendingDrawCount > 0;
                if (isMyRouletteDraw)
                {
                    _passBtn.SetText(CardGameLang.Get("UI.DrawCardButton"));
                    _passBtn.GlowWhenAlert = !mgr.UnoRouletteResolving;
                }
                else if (hasStackPenalty && isMyTurn)
                {
                    _passBtn.SetText(CardGameLang.Get("UI.DrawStackButton", mgr.UnoPendingDrawCount));
                    _passBtn.GlowWhenAlert = !waitingOnChoice;
                }
                else
                {
                    _passBtn.SetText(CardGameLang.Get(mgr.UnoHasDrawnThisTurn && mgr.CurrentTurnSeat == mySeat
                        ? "UI.PassTurnButton"
                        : "UI.DrawCardButton"));
                    _passBtn.GlowWhenAlert = false;
                }

                _playBtn.IsDisabled = !isMyTurn || waitingOnChoice;
                _passBtn.IsDisabled = isMyRouletteDraw ? mgr.UnoRouletteResolving : (!isMyTurn || waitingOnChoice);
            }

            _forfeitBtn.SetText(CardGameLang.Get(isHoldEm ? "UI.FoldButton" : "UI.ForfeitButton"));
            _forfeitBtn.IsDisabled = waitingOnChoice;

            for (int i = 0; i < CardGameManager.MaxSeats; i++)
            {
                bool showCatchBtn = isUno && mgr.GameInProgress && i != mySeat && mgr.Seats[i].IsActiveInRound;
                if (showCatchBtn)
                {
                    _catchUnoButtons[i].IsDisabled = waitingOnChoice;
                    _catchUnoButtons[i].GlowWhenAlert = !waitingOnChoice && mgr.Seats[i].Hand.Count == 1 && !mgr.Seats[i].CalledUno;
                    if (_catchUnoButtons[i].Parent == null)
                        _tableBodyContainer.Append(_catchUnoButtons[i]);
                }
                else
                {
                    _catchUnoButtons[i].Remove();
                }
            }

            if (_pendingWildCard.HasValue || isMyRoulettePick)
            {
                _wildModalPrompt.SetText(CardGameLang.Get(isMyRoulettePick ? "UI.ChooseRouletteColorPrompt" : "UI.ChooseWildColorPrompt"));
                if (_wildColorModal.Parent == null)
                    _tableBodyContainer.Append(_wildColorModal);
            }
            else
            {
                _wildColorModal.Remove();
            }

            if (isMySwapPick)
            {
                RefreshSwapTargetModal(mySeat);
                if (_swapTargetModal.Parent == null)
                    _tableBodyContainer.Append(_swapTargetModal);
            }
            else
            {
                _swapTargetModal.Remove();
                _lastSwapModalKey = "";
            }

            bool showRouletteReveal = isUno && mgr.IsUnoMercy && mgr.GameInProgress && mgr.UnoRouletteDrawing && mgr.UnoRouletteRevealedCards.Count > 0;
            if (showRouletteReveal)
            {
                var currentRouletteIds = mgr.UnoRouletteRevealedCards.Select(c => c.Id).ToList();
                if (!currentRouletteIds.SequenceEqual(_lastRenderedRouletteCards) || mgr.UnoRouletteResolving != _lastRouletteResolving || _rouletteRevealPanel.Parent == null)
                {
                    _lastRenderedRouletteCards = currentRouletteIds;
                    _lastRouletteResolving = mgr.UnoRouletteResolving;
                    RefreshRouletteRevealUI();
                }

                if (_rouletteRevealPanel.Parent == null)
                    _tableBodyContainer.Append(_rouletteRevealPanel);
            }
            else
            {
                _rouletteRevealPanel.Remove();
                _lastRenderedRouletteCards.Clear();
                _lastRouletteResolving = false;
            }

            if (isHoldEm && mySeat >= 0)
            {
                if (_retreatBtn.Parent == null) _handPanel.Append(_retreatBtn);
                if (_retreatBtn.IsMouseHovering)
                    Main.instance.MouseText(CardGameLang.Get("UI.RetreatTooltip", CardGameLang.FormatCoins(myStack)));

                if (!mgr.GameInProgress)
                {
                    if (_addBuyInBtn.Parent == null) _handPanel.Append(_addBuyInBtn);
                    if (_sellItemBtn.Parent == null) _handPanel.Append(_sellItemBtn);

                    if (_addBuyInBtn.IsMouseHovering)
                        Main.instance.MouseText(CardGameLang.Get("UI.AddBuyInTooltip", CardGameLang.FormatCoins(mgr.BetAmountCopper)));

                    _sellItemBtn.GlowWhenAlert = mgr.IsLocalPlayerLowOnFunds();
                    if (_sellItemBtn.IsMouseHovering)
                    {
                        if (CardGameManager.TryGetSellableLocalItem(out Item sellItem, out int sellVal))
                            Main.instance.MouseText(CardGameLang.Get("UI.SellItemTooltip", $"{sellItem.Name} ({sellItem.stack})", CardGameLang.FormatCoins(sellVal)));
                        else
                            Main.instance.MouseText(CardGameLang.Get("UI.SellItemNoneTooltip"));
                    }
                }
                else
                {
                    _addBuyInBtn.Remove();
                    _sellItemBtn.Remove();
                }
            }
            else
            {
                _addBuyInBtn.Remove();
                _sellItemBtn.Remove();
                _retreatBtn.Remove();
            }

            if (isHoldEm && mgr.GameInProgress)
            {
                _pileComboText.SetText(CardGameLang.Get("UI.HoldEmCommunityHeader",
                    mgr.HoldEmStreet.ToString(),
                    CardGameLang.FormatCoins(mgr.CurrentStreetHighBetCopper)));
                _pileComboText.TextColor = Color.White;
            }
            else if (!isUno)
            {
                _pileComboText.TextColor = Color.White;
            }

            for (int i = _flyingDiscards.Count - 1; i >= 0; i--)
            {
                if (_flyingDiscards[i].Finished)
                {
                    _flyingDiscards[i].Remove();
                    _flyingDiscards.RemoveAt(i);
                }
            }
        }

        private static void StyleModeTab(ResponsiveButton tab, bool active, Color activeColor, bool locked)
        {
            tab.IsDisabled = locked && !active;
            tab.BaseColor = active ? activeColor : new Color(26, 34, 42, locked ? 150 : 220);
            tab.BaseBorderColor = active ? Color.Gold : new Color(20, 30, 45);
        }

        private void RefreshPileUI(List<PlayingCard> pile, int fromSeat, int localSeat)
        {
            _pileContainer.RemoveAllChildren();
            var mgr = CardGameManager.Instance;

            if (pile.Count == 0)
            {
                if (mgr.CurrentMode == CardGameMode.President || mgr.CurrentMode == CardGameMode.TexasHoldEm)
                    _pileComboText.SetText(CardGameLang.Get("UI.CenterPileEmpty"));
                return;
            }

            if (mgr.CurrentMode == CardGameMode.President)
            {
                EvaluatedHand eval = CardHandEvaluator.Evaluate(pile, mgr.HardMode);
                _pileComboText.SetText(CardGameLang.Get("UI.CenterPileHeader", eval.DisplayName));
            }

            Vector2 spawnOffset = (fromSeat == localSeat)
                ? new Vector2(0f, 165f)
                : new Vector2((Math.Max(0, fromSeat) * 265f) - 310f, -110f);

            float cardScale = mgr.CurrentMode == CardGameMode.Uno ? 1.24f : 1.38f;
            float cardWidth = 56f * cardScale;
            float cardHeight = 80f * cardScale;

            float usableWidth = _pileContainer.Width.Pixels - 16f;
            float maxStep = cardWidth + 14f;
            float step = pile.Count <= 1 ? 0f : Math.Min(maxStep, (usableWidth - cardWidth) / (pile.Count - 1));
            float totalOccupiedWidth = cardWidth + (pile.Count - 1) * step;
            float startX = Math.Max(8f, (_pileContainer.Width.Pixels - totalOccupiedWidth) * 0.5f);
            float topY = Math.Max(4f, (_pileContainer.Height.Pixels - cardHeight) * 0.5f);

            for (int i = 0; i < pile.Count; i++)
            {
                float startRot = mgr.CurrentMode == CardGameMode.TexasHoldEm ? 0f : (i - (pile.Count - 1) * 0.5f) * 0.16f;
                var cardElem = new UICardElement(pile[i], interactive: false, scale: cardScale, spawnOffset: spawnOffset, spawnRotation: startRot);
                cardElem.Left.Set(startX + i * step, 0f);
                cardElem.Top.Set(topY, 0f);
                _pileContainer.Append(cardElem);
            }
        }

        private void RefreshHandUI(List<PlayingCard> myHand)
        {
            _handContainer.RemoveAllChildren();
            if (myHand.Count == 0)
            {
                _activeHandElements.Clear();
                return;
            }

            var mgr = CardGameManager.Instance;
            bool interactiveHand = mgr.CurrentMode != CardGameMode.TexasHoldEm
                && !_pendingWildCard.HasValue
                && !_pendingSwapCard.HasValue
                && !mgr.UnoAwaitingRouletteColor
                && !mgr.UnoRouletteDrawing;

            float cardWidth = 56f * HandCardScale;
            float cardHeight = 80f * HandCardScale;
            float usableWidth = _handContainer.Width.Pixels - 16f;
            float maxStep = cardWidth + 9f;
            float step = myHand.Count <= 1 ? 0f : Math.Min(maxStep, (usableWidth - cardWidth) / (myHand.Count - 1));
            float totalOccupiedWidth = cardWidth + (myHand.Count - 1) * step;
            float startX = Math.Max(8f, (_handContainer.Width.Pixels - totalOccupiedWidth) * 0.5f);
            float targetY = Math.Max(14f, (_handContainer.Height.Pixels - cardHeight) * 0.5f + 4f);

            var nextDict = new Dictionary<byte, UICardElement>();

            for (int i = 0; i < myHand.Count; i++)
            {
                PlayingCard card = myHand[i];
                float targetX = startX + i * step;

                if (_activeHandElements.TryGetValue(card.Id, out var existingElem))
                {
                    existingElem.Card = card;
                    existingElem.Interactive = interactiveHand;
                    existingElem.SetScale(HandCardScale);
                    existingElem.SetSlideTarget(targetX, targetY);
                    existingElem.IsSelected = interactiveHand && _selectedHandCardIds.Contains(card.Id);
                    _handContainer.Append(existingElem);
                    nextDict[card.Id] = existingElem;
                }
                else
                {
                    var newElem = new UICardElement(card, interactive: interactiveHand, scale: HandCardScale, onCardPressed: elem =>
                    {
                        if (!elem.Interactive || _pendingWildCard.HasValue || _pendingSwapCard.HasValue || CardGameManager.Instance.UnoAwaitingRouletteColor || CardGameManager.Instance.UnoRouletteDrawing)
                            return;

                        if (CardGameManager.Instance.CurrentMode == CardGameMode.Uno)
                        {
                            bool wasSelected = _selectedHandCardIds.Contains(elem.Card.Id);
                            _selectedHandCardIds.Clear();
                            if (!wasSelected)
                                _selectedHandCardIds.Add(elem.Card.Id);

                            foreach (var kvp in _activeHandElements)
                                kvp.Value.IsSelected = _selectedHandCardIds.Contains(kvp.Key);
                        }
                        else
                        {
                            if (_selectedHandCardIds.Contains(elem.Card.Id))
                                _selectedHandCardIds.Remove(elem.Card.Id);
                            else
                                _selectedHandCardIds.Add(elem.Card.Id);

                            elem.IsSelected = _selectedHandCardIds.Contains(elem.Card.Id);
                        }

                        SoundEngine.PlaySound(SoundID.MenuTick);
                    }, spawnOffset: new Vector2(0f, -45f));

                    newElem.Left.Set(targetX, 0f);
                    newElem.Top.Set(targetY, 0f);
                    newElem.IsSelected = interactiveHand && _selectedHandCardIds.Contains(card.Id);
                    _handContainer.Append(newElem);
                    nextDict[card.Id] = newElem;
                }
            }

            _activeHandElements.Clear();
            foreach (var kvp in nextDict)
                _activeHandElements[kvp.Key] = kvp.Value;
        }
    }
}