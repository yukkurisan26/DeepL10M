using System;
using System.Threading.Tasks;
using DeepLMetro.Models;
using DeepLMetro.Services;
using DeepLMetro.Views;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace DeepLMetro
{
    public sealed partial class MainPage : Page
    {
        private readonly TranslationService _service = new TranslationService();
        private bool _isInitializing = true;
        private string _lastTranslatedText = string.Empty;
        private string _lastDetectedSource = string.Empty;

        public MainPage()
        {
            InitializeComponent();
            InitializeLanguages();
            _isInitializing = false;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            UpdateEngineBadge();

            var item = e.Parameter as HistoryItem;
            if (item != null)
            {
                SourceTextBox.Text = item.SourceText ?? string.Empty;
                SetResultText(item.TranslatedText ?? string.Empty, item.SourceLang, item.EngineName);
                SelectLanguage(SourceLangBox, item.SourceLang);
                SelectLanguage(TargetLangBox, item.TargetLang);
            }
        }

        private void InitializeLanguages()
        {
            SourceLangBox.ItemsSource = LanguageCatalog.SourceLanguages;
            TargetLangBox.ItemsSource = LanguageCatalog.TargetLanguages;

            SelectLanguage(SourceLangBox, SettingsService.LastSourceLang);
            SelectLanguage(TargetLangBox, SettingsService.LastTargetLang);
            if (SourceLangBox.SelectedIndex < 0) SourceLangBox.SelectedIndex = 0;
            if (TargetLangBox.SelectedIndex < 0) TargetLangBox.SelectedIndex = 0;
        }

        private static void SelectLanguage(ComboBox box, string code)
        {
            if (box == null || box.ItemsSource == null || string.IsNullOrEmpty(code)) return;
            for (int i = 0; i < box.Items.Count; i++)
            {
                var opt = box.Items[i] as LanguageOption;
                if (opt != null && string.Equals(opt.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedIndex = i;
                    return;
                }
            }
        }

        private void UpdateEngineBadge()
        {
            if (SettingsService.UseDeepL)
            {
                var key = SettingsService.DeepLApiKey;
                if (string.IsNullOrEmpty(key))
                {
                    EngineBadgeText.Text = "DeepL API (キー未設定)";
                }
                else
                {
                    EngineBadgeText.Text = SettingsService.IsFreeKey(key) ? "DeepL API Free" : "DeepL API Pro";
                }
            }
            else
            {
                EngineBadgeText.Text = "キーなし (MyMemory)";
            }
        }

        private void LangBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            var src = SourceLangBox.SelectedItem as LanguageOption;
            var tgt = TargetLangBox.SelectedItem as LanguageOption;
            if (src != null) SettingsService.LastSourceLang = src.Code;
            if (tgt != null) SettingsService.LastTargetLang = tgt.Code;
        }

        private void SourceTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var len = SourceTextBox.Text != null ? SourceTextBox.Text.Length : 0;
            CharCountText.Text = string.Format("{0} 文字", len);
        }

        private async void TranslateButton_Click(object sender, RoutedEventArgs e)
        {
            await RunTranslateAsync();
        }

        private async Task RunTranslateAsync()
        {
            ErrorBanner.Visibility = Visibility.Collapsed;
            StatusFooterText.Text = string.Empty;

            var source = SourceLangBox.SelectedItem as LanguageOption;
            var target = TargetLangBox.SelectedItem as LanguageOption;
            if (target == null) return;

            var text = SourceTextBox.Text ?? string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                ShowError("翻訳するテキストを入力してください。");
                return;
            }

            SetBusy(true);
            try
            {
                var result = await _service.TranslateAsync(text, source, target);
                _lastDetectedSource = result.DetectedSourceLanguage;
                SetResultText(result.TranslatedText, result.DetectedSourceLanguage, result.EngineName);

                await HistoryStore.AddAsync(new HistoryItem
                {
                    Timestamp = DateTime.Now.ToString("yyyy/MM/dd HH:mm"),
                    SourceLang = string.IsNullOrEmpty(result.DetectedSourceLanguage) ? (source != null ? source.Code : "AUTO") : result.DetectedSourceLanguage,
                    TargetLang = target.Code,
                    SourceText = text.Trim(),
                    TranslatedText = result.TranslatedText,
                    EngineName = result.EngineName
                });
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetResultText(string text, string detectedSource, string engineName)
        {
            _lastTranslatedText = text ?? string.Empty;
            if (string.IsNullOrEmpty(_lastTranslatedText))
            {
                ResultTextBlock.Text = "ここに翻訳結果が表示されます";
                ResultTextBlock.Foreground = (Brush)Application.Current.Resources["DeepLMutedBrush"];
                ResultLabelText.Text = "翻訳結果";
            }
            else
            {
                ResultTextBlock.Text = _lastTranslatedText;
                ResultTextBlock.Foreground = (Brush)Application.Current.Resources["DeepLTextBrush"];
                var detectedDisplay = string.IsNullOrEmpty(detectedSource)
                    ? string.Empty
                    : string.Format("（検出: {0}）", LanguageCatalog.GetDisplayName(detectedSource));
                ResultLabelText.Text = "翻訳結果" + detectedDisplay;
                if (!string.IsNullOrEmpty(engineName))
                {
                    StatusFooterText.Text = "使用エンジン: " + engineName;
                }
            }
        }

        private void SetBusy(bool busy)
        {
            BusyPanel.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            BusyRing.IsActive = busy;
            TranslateButton.IsEnabled = !busy;
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message ?? "翻訳に失敗しました。";
            ErrorBanner.Visibility = Visibility.Visible;
        }

        private void SwapButton_Click(object sender, RoutedEventArgs e)
        {
            var src = SourceLangBox.SelectedItem as LanguageOption;
            var tgt = TargetLangBox.SelectedItem as LanguageOption;
            if (src == null || tgt == null) return;

            var oldSrcCode = src.Code;
            if (oldSrcCode == "AUTO" && !string.IsNullOrEmpty(_lastDetectedSource))
            {
                oldSrcCode = _lastDetectedSource;
            }

            var newSrcCode = MapTargetToSource(tgt.Code);
            var newTgtCode = MapSourceToTarget(oldSrcCode);

            _isInitializing = true;
            SelectLanguage(SourceLangBox, newSrcCode);
            SelectLanguage(TargetLangBox, newTgtCode);
            _isInitializing = false;

            SettingsService.LastSourceLang = ((LanguageOption)SourceLangBox.SelectedItem).Code;
            SettingsService.LastTargetLang = ((LanguageOption)TargetLangBox.SelectedItem).Code;

            if (!string.IsNullOrEmpty(_lastTranslatedText))
            {
                SourceTextBox.Text = _lastTranslatedText;
                SetResultText(string.Empty, string.Empty, string.Empty);
            }
        }

        private static string MapTargetToSource(string targetCode)
        {
            var upper = (targetCode ?? string.Empty).ToUpperInvariant();
            if (upper.StartsWith("EN")) return "EN";
            if (upper.StartsWith("ZH")) return "ZH";
            if (upper.StartsWith("PT")) return "PT";
            return upper;
        }

        private static string MapSourceToTarget(string sourceCode)
        {
            var upper = (sourceCode ?? string.Empty).ToUpperInvariant();
            if (upper == "AUTO") return "JA";
            if (upper == "EN") return "EN-US";
            if (upper == "ZH") return "ZH-HANS";
            if (upper == "PT") return "PT-BR";
            return upper;
        }

        private async void PasteButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var content = Clipboard.GetContent();
                if (content.Contains(StandardDataFormats.Text))
                {
                    SourceTextBox.Text = await content.GetTextAsync();
                    StatusFooterText.Text = "クリップボードから貼り付けました";
                }
            }
            catch (Exception ex)
            {
                ShowError("貼り付けに失敗しました: " + ex.Message);
            }
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_lastTranslatedText))
            {
                StatusFooterText.Text = "コピーする翻訳結果がありません";
                return;
            }

            var pkg = new DataPackage();
            pkg.SetText(_lastTranslatedText);
            Clipboard.SetContent(pkg);
            StatusFooterText.Text = "翻訳結果をクリップボードにコピーしました";
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            SourceTextBox.Text = string.Empty;
            SetResultText(string.Empty, string.Empty, string.Empty);
            ErrorBanner.Visibility = Visibility.Collapsed;
            StatusFooterText.Text = string.Empty;
            _lastDetectedSource = string.Empty;
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(SettingsPage));
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(HistoryPage));
        }
    }
}
