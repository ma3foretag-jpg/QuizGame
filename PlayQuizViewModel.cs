using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Media;

namespace QuizGame
{
    public class PlayQuizViewModel : INotifyPropertyChanged
    {
        private Quiz _quiz = new Quiz();                           // initieras för null-säkerhet
        private Question _currentQuestion = new Question();        // initieras för null-säkerhet
        private string _answerFeedback = "";

        private int _currentIndex;
        private int _correctCount;

        public Question CurrentQuestion
        {
            get => _currentQuestion;
            private set { _currentQuestion = value; OnPropertyChanged(nameof(CurrentQuestion)); }
        }

        public string QuizTitle => _quiz?.Name ?? "";

        public int Score => _correctCount;

        public string AnswerFeedback
        {
            get => _answerFeedback;
            private set { _answerFeedback = value; OnPropertyChanged(nameof(AnswerFeedback)); }
        }

        private Brush _feedbackColor = Brushes.Black;
        public Brush FeedbackColor
        {
            get => _feedbackColor;
            private set { _feedbackColor = value; OnPropertyChanged(nameof(FeedbackColor)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public void StartQuiz(Quiz quiz)
        {
            if (quiz == null || quiz.Questions.Count == 0)
                throw new ArgumentException("Quiz måste innehålla minst en fråga.");

            _quiz = quiz;
            _quiz.Questions = _quiz.Questions.OrderBy(q => Guid.NewGuid()).ToList();
            _currentIndex = 0;
            _correctCount = 0;
            AnswerFeedback = "";
            FeedbackColor = Brushes.Black;

            CurrentQuestion = _quiz.Questions[_currentIndex];
        }

        public bool HasNext => _quiz != null && _currentIndex < _quiz.Questions.Count;

        public bool CheckAnswer(int selectedIndex)
        {
            if (_currentQuestion == null) return false;

            bool correct = selectedIndex == _currentQuestion.CorrectIndex;
            if (correct) _correctCount++;

            AnswerFeedback = correct ? "Rätt!" : $"Fel! Rätt svar: {_currentQuestion.Options[_currentQuestion.CorrectIndex]}";
            FeedbackColor = correct ? Brushes.Green : Brushes.Red;

            return correct;
        }

        public void NextQuestion()
        {
            _currentIndex++;
            if (_currentIndex < _quiz.Questions.Count)
            {
                CurrentQuestion = _quiz.Questions[_currentIndex];
                AnswerFeedback = "";
                FeedbackColor = Brushes.Black;
            }
            else
            {
                CurrentQuestion = new Question { Text = "", Options = new List<string> { "", "", "" }, CorrectIndex = 0 };
                AnswerFeedback = $"Quiz klart! {_correctCount} av {_quiz.Questions.Count} rätt ({Math.Round((_correctCount / (double)_quiz.Questions.Count) * 100)}%)";
                FeedbackColor = Brushes.Black;
            }

            OnPropertyChanged(nameof(QuizTitle));
            OnPropertyChanged(nameof(Score));
        }
    }
}
