// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Screens.Select;
using osu.Game.Utils;
using osuTK;
using PerformanceCalculatorGUI.Components.TextBoxes;
using PerformanceCalculatorGUI.Screens;

namespace PerformanceCalculatorGUI.Components
{
    public partial class BeatmapCard : OsuClickableContainer, IHasContextMenu
    {
        private readonly ProcessorWorkingBeatmap beatmap;

        [Resolved(canBeNull: true)]
        private OverlayColourProvider? colourProvider { get; set; }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved]
        private LargeTextureStore textures { get; set; } = null!;

        [Resolved]
        private Bindable<IReadOnlyList<Mod>> mods { get; set; } = null!;

        [Resolved]
        private PerformanceCalculatorSceneManager sceneManager { get; set; } = null!;

        [Resolved]
        private Bindable<RulesetInfo> ruleset { get; set; } = null!;

        private ModSettingChangeTracker? modSettingChangeTracker;
        private OsuSpriteText bpmText = null!;
        private FillFlowContainer<BeatmapTitleWedge.StatisticDifficulty> statisticsFlow = null!;

        private TruncatingSpriteText difficultyText = null!;
        private Container statisticsContainer = null!;
        private FillFlowContainer bpmContainer = null!;
        private TruncatingSpriteText mapperText = null!;

        public BeatmapCard(ProcessorWorkingBeatmap beatmap)
            : base(HoverSampleSet.Button)
        {
            this.beatmap = beatmap;
            RelativeSizeAxes = Axes.X;
            Height = 55;
            CornerRadius = ExtendedLabelledTextBox.CORNER_RADIUS;
        }

        [BackgroundDependencyLoader]
        private void load(GameHost host)
        {
            Masking = true;
            BorderColour = colourProvider?.Light1 ?? colours.GreyVioletLighter;

            var rulesetInstance = beatmap.BeatmapInfo.Ruleset.CreateInstance();
            AddRange(new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = colourProvider?.Background5 ?? colours.Gray1
                },
                new BufferedContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Alpha = 0.35f,
                    Children = new Drawable[]
                    {
                        new Sprite
                        {
                            RelativeSizeAxes = Axes.Both,
                            Texture = textures.Get($"https://assets.ppy.sh/beatmaps/{beatmap.BeatmapSetInfo.OnlineID}/covers/cover.jpg"),
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            FillMode = FillMode.Fill
                        }
                    }
                },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Children =
                    [
                        new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Padding = new MarginPadding
                            {
                                Horizontal = 15,
                                Vertical = 5,
                            },
                            Children =
                            [
                                new TruncatingSpriteText
                                {
                                    Font = OsuFont.Style.Title.With(size: 20),
                                    Text = new RomanisableString(beatmap.Metadata.TitleUnicode, beatmap.Metadata.Title),
                                    MaxWidth = 600
                                },
                                new TruncatingSpriteText
                                {
                                    Font = OsuFont.Style.Heading2.With(size: 12),
                                    Text = new RomanisableString(beatmap.Metadata.ArtistUnicode, beatmap.Metadata.Artist),
                                    MaxWidth = 600
                                },
                            ],
                        },
                        statisticsContainer = new Container
                        {
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            AutoSizeAxes = Axes.Both,
                            Masking = true,
                            CornerRadius = ExtendedLabelledTextBox.CORNER_RADIUS,
                            Margin = new MarginPadding { Horizontal = 2 },
                            Children =
                            [
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = colourProvider?.Background6 ?? colours.Gray2,
                                    Alpha = 0.8f,
                                },
                                bpmContainer = new FillFlowContainer
                                {
                                    Anchor = Anchor.TopRight,
                                    Origin = Anchor.TopRight,
                                    Direction = FillDirection.Horizontal,
                                    AutoSizeAxes = Axes.Both,
                                    Padding = new MarginPadding
                                    {
                                        Horizontal = 15,
                                        Top = 5,
                                    },
                                    Children = new Drawable[]
                                    {
                                        new BeatmapStatisticIcon(BeatmapStatisticsIconType.Bpm)
                                        {
                                            Anchor = Anchor.Centre,
                                            Origin = Anchor.Centre,
                                            Size = new Vector2(14)
                                        },
                                        bpmText = new OsuSpriteText
                                        {
                                            Anchor = Anchor.Centre,
                                            Origin = Anchor.Centre,
                                            Font = OsuFont.GetFont(size: 12)
                                        }
                                    }
                                },
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Vertical,
                                    Spacing = new Vector2(5),
                                    Children = new Drawable[]
                                    {
                                        new FillFlowContainer
                                        {
                                            Direction = FillDirection.Horizontal,
                                            AutoSizeAxes = Axes.Both,
                                            Padding = new MarginPadding
                                            {
                                                Horizontal = 15,
                                                Top = 5,
                                            },
                                            Children = new[]
                                            {
                                                rulesetInstance.CreateIcon().With(i => // this isn't updated because we want to show beatmap ruleset
                                                {
                                                    i.Size = new Vector2(12);
                                                    i.Anchor = Anchor.BottomLeft;
                                                    i.Origin = Anchor.BottomLeft;
                                                    i.Margin = new MarginPadding { Right = 2 };
                                                }),
                                                difficultyText = new TruncatingSpriteText
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Text = beatmap.BeatmapInfo.DifficultyName,
                                                    Font = OsuFont.Style.Heading2.With(size: 12)
                                                },
                                                new OsuSpriteText
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Text = " mapped by ",
                                                    Font = OsuFont.Default.With(size: 10)
                                                },
                                                mapperText = new TruncatingSpriteText
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Text = beatmap.Metadata.Author.Username,
                                                    Font = OsuFont.Default.With(size: 10, weight: FontWeight.SemiBold),
                                                    MaxWidth = 50
                                                }
                                            }
                                        },
                                        statisticsFlow = new FillFlowContainer<BeatmapTitleWedge.StatisticDifficulty>
                                        {
                                            AutoSizeAxes = Axes.Both,
                                            AlwaysPresent = true,
                                            Padding = new MarginPadding
                                            {
                                                Horizontal = 15,
                                                Bottom = 5,
                                            },
                                            Spacing = new Vector2(5),
                                        }
                                    }
                                }
                            ],
                        },
                    ]
                },
            });

            Action = () => { host.OpenUrlExternally($"https://osu.ppy.sh/beatmaps/{beatmap.BeatmapInfo.OnlineID}"); };

            mods.BindValueChanged(_ =>
            {
                modSettingChangeTracker?.Dispose();
                modSettingChangeTracker = new ModSettingChangeTracker(mods.Value);
                modSettingChangeTracker.SettingChanged += _ => updateStatistics();
                updateStatistics();
            }, true);

            ruleset.BindValueChanged(_ => updateStatistics());
        }

        protected override bool OnHover(HoverEvent e)
        {
            BorderThickness = 2;
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            BorderThickness = 0;
            base.OnHoverLost(e);
        }

        private void updateStatistics()
        {
            double rate = ModUtils.CalculateRateWithMods(mods.Value);

            int bpmMax = FormatUtils.RoundBPM(beatmap.Beatmap.ControlPointInfo.BPMMaximum, rate);
            int bpmMin = FormatUtils.RoundBPM(beatmap.Beatmap.ControlPointInfo.BPMMinimum, rate);
            int mostCommonBPM = FormatUtils.RoundBPM(60000 / beatmap.Beatmap.GetMostCommonBeatLength(), rate);

            string labelText = bpmMin == bpmMax
                ? $"{bpmMin}"
                : $"{bpmMin}-{bpmMax} (mostly {mostCommonBPM})";

            bpmText.Text = labelText;

            statisticsFlow.Clear();
            var rulesetInstance = ruleset.Value.CreateInstance();

            var difficultyStats = rulesetInstance.GetBeatmapAttributesForDisplay(beatmap.BeatmapInfo, mods.Value)
                                                 .Select(s => new BeatmapTitleWedge.StatisticDifficulty
                                                 {
                                                     Width = 110,
                                                     Value = new BeatmapTitleWedge.StatisticDifficulty.Data(s),
                                                     Scale = new Vector2(0.75f)
                                                 })
                                                 .ToArray();

            statisticsFlow.AddRange(difficultyStats);
        }

        protected override void Update()
        {
            base.Update();

            difficultyText.MaxWidth = Math.Max(10, statisticsContainer.DrawWidth - bpmContainer.DrawWidth - mapperText.DrawWidth - 65);
        }

        public MenuItem[] ContextMenuItems
        {
            get
            {
                if (beatmap.BeatmapInfo.OnlineID <= 0)
                    return [];

                var items = new List<MenuItem>();

                if (sceneManager.CurrentScreen is not SimulateScreen)
                    items.Add(new OsuMenuItem("Open simulate", MenuItemType.Standard, () => sceneManager.SwitchToSimulate(beatmap.BeatmapInfo.OnlineID)));

                if (sceneManager.CurrentScreen is not BeatmapLeaderboardScreen)
                    items.Add(new OsuMenuItem("Open leaderboard", MenuItemType.Standard, () => sceneManager.SwitchToBeatmapLeaderboard(beatmap.BeatmapInfo.OnlineID)));

                return items.ToArray();
            }
        }
    }
}
