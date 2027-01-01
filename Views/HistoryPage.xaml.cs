using DeepLMetro.Models;
using DeepLMetro.Services;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace DeepLMetro.Views
{
    public sealed partial class HistoryPage : Page
    {
        public HistoryPage()
        {
            InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            await ReloadAsync();
        }

        private async System.Threading.Tasks.Task ReloadAsync()
        {
            var items = await HistoryStore.LoadAsync();
            HistoryList.ItemsSource = items;
            EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void HistoryList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as HistoryItem;
            if (item != null)
            {
                Frame.Navigate(typeof(MainPage), item);
            }
        }

        private async void ClearAllButton_Click(object sender, RoutedEventArgs e)
        {
            await HistoryStore.ClearAsync();
            await ReloadAsync();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }
    }
}
