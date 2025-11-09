using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace QuizGame
{
    public partial class MainWindow : Window
    {
        private List<Question> _questions = new List<Question>();
        private Quiz _currentQuiz;

        // Spela quiz
        private Quiz _quizToPlay;
        private int _currentIndex;
        private int _correctCount;

        // Redigera quiz
        private Quiz _quizToEdit;
        private int _editQuestionIndex = -1;
        private bool _isEditing = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        // ----- Huvudmeny -----
        private void CreateQuizButton_Click(object sender, RoutedEventArgs e)
        {
            CreateEditPanel.Visibility = Visibility.Visible;
            PlayPanel.Visibility = Visibility.Collapsed;
            _isEditing = false;

            _questions.Clear();
            QuestionsListBox.Items.Clear();
            QuizNameTextBox.Text = "";
            SaveFeedbackText.Text = "";
            _quizToEdit = null;
            _editQuestionIndex = -1;
        }

        private void PlayQuizButton_Click(object sender, RoutedEventArgs e)
        {
            _isEditing = false;
            CreateEditPanel.Visibility = Visibility.Collapsed;
            PlayPanel.Visibility = Visibility.Visible;
            QuestionPanel.Visibility = Visibility.Collapsed;
            SavedQuizListBox.Visibility = Visibility.Visible;

            LoadSavedQuizList();
        }

        private void EditQuizButton_Click(object sender, RoutedEventArgs e)
        {
            _isEditing = true;
            CreateEditPanel.Visibility = Visibility.Collapsed;
            PlayPanel.Visibility = Visibility.Visible;
            QuestionPanel.Visibility = Visibility.Collapsed;
            SavedQuizListBox.Visibility = Visibility.Visible;

            LoadSavedQuizList();
        }

        // ----- Skapa / Lägg till frågor -----
        private void AddQuestionButton_Click(object sender, RoutedEventArgs e)
        {
            string questionText = QuestionTextBox.Text.Trim();
            string opt1 = Option1TextBox.Text.Trim();
            string opt2 = Option2TextBox.Text.Trim();
            string opt3 = Option3TextBox.Text.Trim();
            string correctStr = CorrectIndexTextBox.Text.Trim();

            if (string.IsNullOrEmpty(questionText) || string.IsNullOrEmpty(opt1) ||
                string.IsNullOrEmpty(opt2) || string.IsNullOrEmpty(opt3) || string.IsNullOrEmpty(correctStr))
            {
                MessageBox.Show("Fyll i alla fält!");
                return;
            }

            if (!int.TryParse(correctStr, out int correctIndex) || correctIndex < 1 || correctIndex > 3)
            {
                MessageBox.Show("Rätt svar måste vara 1, 2 eller 3");
                return;
            }

            var question = new Question
            {
                Text = questionText,
                Options = new List<string> { opt1, opt2, opt3 },
                CorrectIndex = correctIndex - 1
            };

            if (_quizToEdit != null && _editQuestionIndex != -1)
            {
                // Uppdatera befintlig fråga
                _quizToEdit.Questions[_editQuestionIndex] = question;
                QuestionsListBox.Items[_editQuestionIndex] = question.Text;
                _editQuestionIndex = -1;
            }
            else
            {
                _questions.Add(question);
                QuestionsListBox.Items.Add(question.Text);
            }

            // Rensa fält
            QuestionTextBox.Text = "";
            Option1TextBox.Text = "";
            Option2TextBox.Text = "";
            Option3TextBox.Text = "";
            CorrectIndexTextBox.Text = "";
        }

        private async void SaveQuizButton_Click(object sender, RoutedEventArgs e)
        {
            string quizName = QuizNameTextBox.Text.Trim();
            if (string.IsNullOrEmpty(quizName))
            {
                MessageBox.Show("Skriv ett namn på quizet!");
                return;
            }

            Quiz quizToSave = _quizToEdit ?? new Quiz { Name = quizName, Questions = _questions };

            if (quizToSave.Questions.Count == 0)
            {
                MessageBox.Show("Lägg till minst en fråga!");
                return;
            }

            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuizGame");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                string filePath = Path.Combine(folder, quizToSave.Name + ".json");
                string json = JsonSerializer.Serialize(quizToSave, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);

                SaveFeedbackText.Text = $"Quiz sparat: {quizToSave.Name}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fel vid sparning: " + ex.Message);
            }
        }

        // ----- Spela quiz -----
        private void LoadSavedQuizList()
        {
            SavedQuizListBox.Items.Clear();
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuizGame");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            var files = Directory.GetFiles(folder, "*.json");
            foreach (var f in files)
            {
                string name = Path.GetFileNameWithoutExtension(f);
                SavedQuizListBox.Items.Add(name);
            }
        }

        private void StartSelectedQuiz_Click(object sender, RoutedEventArgs e)
        {
            if (SavedQuizListBox.SelectedItem == null)
            {
                MessageBox.Show("Välj ett quiz!");
                return;
            }

            string quizName = SavedQuizListBox.SelectedItem.ToString();
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuizGame");
            string filePath = Path.Combine(folder, quizName + ".json");

            string json = File.ReadAllText(filePath);
            _quizToPlay = JsonSerializer.Deserialize<Quiz>(json);
            _quizToPlay.Questions = _quizToPlay.Questions.OrderBy(q => Guid.NewGuid()).ToList();

            _currentIndex = 0;
            _correctCount = 0;
            ScoreText.Text = "Poäng: 0";
            ResultText.Text = "";

            SavedQuizListBox.Visibility = Visibility.Collapsed;
            QuestionPanel.Visibility = Visibility.Visible;

            ShowQuestion();
        }

        private void ShowQuestion()
        {
            if (_currentIndex < _quizToPlay.Questions.Count)
            {
                var q = _quizToPlay.Questions[_currentIndex];
                QuizTitleText.Text = _quizToPlay.Name;
                QuestionText.Text = q.Text;
                QuestionText.Foreground = Brushes.Black;

                Option1.Content = q.Options[0];
                Option2.Content = q.Options[1];
                Option3.Content = q.Options[2];

                Option1.IsChecked = false;
                Option2.IsChecked = false;
                Option3.IsChecked = false;

                AnswerFeedback.Text = "";
            }
            else
            {
                double percent = Math.Round((_correctCount / (double)_quizToPlay.Questions.Count) * 100);
                ResultText.Text = $"Quiz klart! {_correctCount} av {_quizToPlay.Questions.Count} rätt ({percent}%)";
                NextButton.IsEnabled = false;
            }
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            var q = _quizToPlay.Questions[_currentIndex];
            int selectedIndex = -1;
            if (Option1.IsChecked == true) selectedIndex = 0;
            else if (Option2.IsChecked == true) selectedIndex = 1;
            else if (Option3.IsChecked == true) selectedIndex = 2;

            if (selectedIndex == -1)
            {
                MessageBox.Show("Välj ett svar!");
                return;
            }

            if (selectedIndex == q.CorrectIndex)
            {
                _correctCount++;
                AnswerFeedback.Text = "Rätt!";
                AnswerFeedback.Foreground = Brushes.Green;
            }
            else
            {
                AnswerFeedback.Text = $"Fel! Rätt svar: {q.Options[q.CorrectIndex]}";
                AnswerFeedback.Foreground = Brushes.Red;
            }

            ScoreText.Text = $"Poäng: {_correctCount}";
            _currentIndex++;

            if (_currentIndex < _quizToPlay.Questions.Count)
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                timer.Tick += (s, ev) => { timer.Stop(); ShowQuestion(); };
                timer.Start();
            }
            else
            {
                ShowQuestion(); // visa slutresultat
            }
        }

        // ----- Redigera quiz -----
        private void SavedQuizListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isEditing && SavedQuizListBox.SelectedItem != null)
            {
                string quizName = SavedQuizListBox.SelectedItem.ToString();
                LoadQuizForEdit(quizName);
            }
        }

        private void LoadQuizForEdit(string quizName)
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuizGame");
            string filePath = Path.Combine(folder, quizName + ".json");
            string json = File.ReadAllText(filePath);
            _quizToEdit = JsonSerializer.Deserialize<Quiz>(json);

            CreateEditPanel.Visibility = Visibility.Visible;
            PlayPanel.Visibility = Visibility.Collapsed;

            QuizNameTextBox.Text = _quizToEdit.Name;
            QuestionsListBox.Items.Clear();
            foreach (var q in _quizToEdit.Questions)
                QuestionsListBox.Items.Add(q.Text);

            _questions.Clear();
            _questions.AddRange(_quizToEdit.Questions);
            _editQuestionIndex = -1;
        }

        private void QuestionsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_quizToEdit != null && QuestionsListBox.SelectedIndex >= 0)
            {
                _editQuestionIndex = QuestionsListBox.SelectedIndex;
                var q = _quizToEdit.Questions[_editQuestionIndex];

                QuestionTextBox.Text = q.Text;
                Option1TextBox.Text = q.Options[0];
                Option2TextBox.Text = q.Options[1];
                Option3TextBox.Text = q.Options[2];
                CorrectIndexTextBox.Text = (q.CorrectIndex + 1).ToString();
            }
        }
    }
}
