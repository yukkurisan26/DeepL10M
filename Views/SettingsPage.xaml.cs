using System;
using DeepLMetro.Services;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace DeepLMetro.Views
{
    public sealed partial class SettingsPage : Page
    {
        private readonly TranslationService _service = new TranslationService();
        private bool _isLoading = true;

        public SettingsPage()
        {
            InitializeComponent();
            ApiKeyBox.Password = SettingsService.DeepLApiKey;
            SelectByTag(EngineModeBox, SettingsService.EngineMode);
            SelectByTag(FormalityBox, SettingsService.Formality);
            _isLoading = false;
        }

        private static void SelectByTag(ComboBox box, string tag)
        {
            for (int i = 0; i < box.Items.Count; i++)
            {
                var item = box.Items[i] as ComboBoxItem;
                if (item != null && string.Equals(item.Tag as string, tag, StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedIndex = i;
                    return;
                }
            }
            if (box.Items.Count > 0) box.SelectedIndex = 0;
        }

        private void EngineModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoading) return;
            var item = EngineModeBox.SelectedItem as ComboBoxItem;
            if (item != null) SettingsService.EngineMode = item.Tag as string;
        }

        private void FormalityBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoading) return;
            var item = FormalityBox.SelectedItem as ComboBoxItem;
            if (item != null) SettingsService.Formality = item.Tag as string;
        }

        private void SaveKeyButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsService.DeepLApiKey = ApiKeyBox.Password;
            var key = SettingsService.DeepLApiKey;
            if (string.IsNullOrEmpty(key))
            {
                ShowUsage("API キーを空で保存しました。");
            }
            else
            {
                var plan = SettingsService.IsFreeKey(key) ? "DeepL API Free" : "DeepL API Pro";
                ShowUsage(string.Format("API キーを保存しました（{0}）。", plan));
            }
        }

        private async void CheckUsageButton_Click(object sender, RoutedEventArgs e)
        {
            var key = (ApiKeyBox.Password ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(key))
            {
                key = SettingsService.DeepLApiKey;
            }

            ShowUsage("使用量を確認中...");
            try
            {
                var usage = await _service.GetDeepLUsageAsync(key);
                var plan = usage.IsFreePlan ? "Free" : "Pro";
                var pct = usage.CharacterLimit > 0
                    ? (int)Math.Round(usage.CharacterCount * 100.0 / usage.CharacterLimit)
                    : 0;
                ShowUsage(string.Format("プラン: {0}\n今月の使用量: {1:N0} / {2:N0} 文字 ({3}%)",
                    plan, usage.CharacterCount, usage.CharacterLimit, pct));
            }
            catch (Exception ex)
            {
                ShowUsage(ex.Message);
            }
        }

        private void ClearKeyButton_Click(object sender, RoutedEventArgs e)
        {
            ApiKeyBox.Password = string.Empty;
            SettingsService.DeepLApiKey = string.Empty;
            ShowUsage("保存していた API キーを削除しました。");
        }

        private void ShowUsage(string text)
        {
            UsageText.Text = text;
            UsageBanner.Visibility = Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }
    }
}
