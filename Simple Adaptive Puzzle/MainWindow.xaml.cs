using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AdaptivePuzzleWpf
{
    public partial class MainWindow : Window
    {
        private readonly Random _random = new Random();

        private readonly Dictionary<int, string> _complexityLabels = new Dictionary<int, string>
        {
            { 1, "Easy" },
            { 2, "Normal" },
            { 3, "Hard" },
            { 4, "Expert" }
        };

        private readonly SolidColorBrush _defaultTileBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#20294D"));
        private readonly SolidColorBrush _correctTileBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#24513E"));
        private readonly SolidColorBrush _wrongTileBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5A2A31"));
        private readonly SolidColorBrush _defaultTileBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3A467E"));
        private readonly SolidColorBrush _correctTileBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4AD297"));
        private readonly SolidColorBrush _wrongTileBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6B6B"));

        private int _level = 1;
        private int _score;
        private int _streak;
        private int _roundsPlayed;
        private int _roundsWon;
        private int _complexity = 1;
        private bool _roundFinished;

        private Puzzle _currentPuzzle;

        public MainWindow()
        {
            InitializeComponent();
            _currentPuzzle = null;
            StartNewPuzzle();
        }

        private void NextPuzzleButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_roundFinished)
            {
                _roundsPlayed++;
                _streak = 0;
            }

            StartNewPuzzle();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            _level = 1;
            _score = 0;
            _streak = 0;
            _roundsPlayed = 0;
            _roundsWon = 0;
            _complexity = 1;
            _roundFinished = false;

            StartNewPuzzle();
        }

        private void StartNewPuzzle()
        {
            TuneComplexity();
            _currentPuzzle = GeneratePuzzle();
            _roundFinished = false;
            RenderPuzzle();
            UpdateStats();
        }

        private void TuneComplexity()
        {
            var accuracy = GetAccuracy();
            if (_streak >= 3 && accuracy >= 70)
            {
                _complexity = Math.Min(4, _complexity + 1);
            }
            else if (_streak == 0 && _roundsPlayed >= 2 && accuracy < 50)
            {
                _complexity = Math.Max(1, _complexity - 1);
            }
        }

        private int GetAccuracy()
        {
            if (_roundsPlayed == 0)
            {
                return 0;
            }

            return (int)Math.Round((double)_roundsWon / _roundsPlayed * 100);
        }

        private Puzzle GeneratePuzzle()
        {
            var rule = BuildRule(_complexity);

            var tileCountByComplexity = new Dictionary<int, int>
            {
                { 1, 6 },
                { 2, 8 },
                { 3, 10 },
                { 4, 12 }
            };

            var maxByComplexity = new Dictionary<int, int>
            {
                { 1, 25 },
                { 2, 40 },
                { 3, 70 },
                { 4, 110 }
            };

            var tileCount = tileCountByComplexity[_complexity];
            var maxValue = maxByComplexity[_complexity];
            var values = new HashSet<int>();

            while (values.Count < tileCount)
            {
                values.Add(_random.Next(2, maxValue + 1));
            }

            var tiles = values.OrderBy(_ => _random.Next()).ToList();
            var answers = tiles.Where(rule.Matcher).ToHashSet();

            // Guarantee at least one valid answer.
            if (answers.Count == 0)
            {
                return GeneratePuzzle();
            }

            return new Puzzle(rule, tiles, answers, new HashSet<int>());
        }

        private Rule BuildRule(int complexity)
        {
            var rules = new List<Rule>
            {
                new Rule(
                    "Pick all numbers divisible by 2",
                    "Even numbers only.",
                    value => value % 2 == 0),
                new Rule(
                    "Pick all numbers divisible by 3",
                    "Multiples of 3 only.",
                    value => value % 3 == 0),
                new Rule(
                    "Pick all prime numbers",
                    "A prime has exactly two factors.",
                    IsPrime),
                new Rule(
                    "Pick numbers where digit sum is even",
                    "Example: 34 -> 3+4=7 (odd), so skip it.",
                    value => value.ToString().Select(ch => ch - '0').Sum() % 2 == 0)
            };

            if (complexity <= 2)
            {
                return rules[_random.Next(0, 2)];
            }

            if (complexity == 3)
            {
                return rules[_random.Next(1, 3)];
            }

            return rules[_random.Next(2, 4)];
        }

        private static bool IsPrime(int value)
        {
            if (value < 2)
            {
                return false;
            }

            for (var i = 2; i <= Math.Sqrt(value); i++)
            {
                if (value % i == 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void RenderPuzzle()
        {
            if (_currentPuzzle == null)
            {
                return;
            }

            RuleText.Text = _currentPuzzle.Rule.Label;
            HintText.Text = _currentPuzzle.Rule.Hint;
            FeedbackText.Text = string.Empty;
            FeedbackText.Foreground = Brushes.White;

            PuzzleGrid.Columns = _complexity >= 3 ? 4 : 3;
            PuzzleGrid.Children.Clear();

            foreach (var value in _currentPuzzle.Tiles)
            {
                var tileButton = new Button
                {
                    Content = value.ToString(),
                    Tag = value,
                    Style = (Style)FindResource("TileButtonStyle"),
                    Background = _defaultTileBackground,
                    Foreground = Brushes.White,
                    BorderBrush = _defaultTileBorder,
                    BorderThickness = new Thickness(1),
                    IsEnabled = true
                };

                tileButton.Click += TileButton_Click;
                PuzzleGrid.Children.Add(tileButton);
            }
        }

        private void TileButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (_roundFinished || _currentPuzzle == null || button == null || !(button.Tag is int))
            {
                return;
            }

            var value = (int)button.Tag;
            if (!_currentPuzzle.Answers.Contains(value))
            {
                button.Background = _wrongTileBackground;
                button.BorderBrush = _wrongTileBorder;
                FinishRound(false, "Not quite. Rule mismatch. The next puzzle will adapt to help you recover.");
                return;
            }

            if (_currentPuzzle.Guessed.Add(value))
            {
                button.Background = _correctTileBackground;
                button.BorderBrush = _correctTileBorder;
            }

            if (_currentPuzzle.Guessed.Count == _currentPuzzle.Answers.Count)
            {
                FinishRound(true, "Nice solve. You found every matching tile.");
            }
        }

        private void FinishRound(bool success, string feedback)
        {
            _roundsPlayed++;
            _roundFinished = true;

            if (success)
            {
                _roundsWon++;
                _streak++;
                _level++;
                _score += 12 + (_complexity * 5);
                FeedbackText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#42D392"));
            }
            else
            {
                _streak = 0;
                _score = Math.Max(0, _score - 7);
                FeedbackText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6B6B"));
            }

            FeedbackText.Text = feedback;
            DisableRemainingTiles();
            UpdateStats();
        }

        private void DisableRemainingTiles()
        {
            foreach (var child in PuzzleGrid.Children)
            {
                var tileButton = child as Button;
                if (tileButton != null)
                {
                    tileButton.IsEnabled = false;
                }
            }
        }

        private void UpdateStats()
        {
            var accuracy = GetAccuracy();
            LevelText.Text = _level.ToString();
            ScoreText.Text = _score.ToString();
            StreakText.Text = _streak.ToString();
            AccuracyText.Text = string.Format("{0}%", accuracy);
            ComplexityText.Text = _complexityLabels[_complexity];
            AdaptationStateText.Text = string.Format(
                "Current adaptation: {0} mode. Rounds won {1}/{2}.",
                _complexityLabels[_complexity],
                _roundsWon,
                _roundsPlayed);
        }

        private sealed class Rule
        {
            public string Label { get; private set; }
            public string Hint { get; private set; }
            public Func<int, bool> Matcher { get; private set; }

            public Rule(string label, string hint, Func<int, bool> matcher)
            {
                Label = label;
                Hint = hint;
                Matcher = matcher;
            }
        }

        private sealed class Puzzle
        {
            public Rule Rule { get; private set; }
            public List<int> Tiles { get; private set; }
            public HashSet<int> Answers { get; private set; }
            public HashSet<int> Guessed { get; private set; }

            public Puzzle(Rule rule, List<int> tiles, HashSet<int> answers, HashSet<int> guessed)
            {
                Rule = rule;
                Tiles = tiles;
                Answers = answers;
                Guessed = guessed;
            }
        }
    }
}