using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class BookingsPage : Page
    {
        public BookingsPage()
        {
            InitializeComponent();
            LoadBookings();
        }

        private void LoadBookings()
        {
            var context = HotelDBEntities.GetContext();

            var bookings = context.Бронирования.ToList();
            var clients = context.Клиенты.ToList();
            var rooms = context.Номера.ToList();

            var result = bookings.Select(b => new
            {
                BookingID = b.id_бронирования,

                ClientName = clients
                    .Where(c => c.id_клиента == b.id_клиента)
                    .Select(c => c.фамилия + " " + c.имя + " " + (c.отчество ?? ""))
                    .FirstOrDefault(),

                RoomNumber = rooms
                    .Where(r => r.id_номера == b.id_номера)
                    .Select(r => r.номер)
                    .FirstOrDefault(),

                CheckIn = b.дата_заезда,
                CheckOut = b.дата_выезда,
                Guests = b.количество_гостей,
                Status = b.статус

            }).ToList();

            BookingsGrid.ItemsSource = result;
            CountText.Text = "Количество бронирований: " + result.Count;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AddEditBookingPage());
        }

        private void RoomsButton_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new RoomsPage());
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (BookingsGrid.SelectedValue == null)
            {
                MessageBox.Show("Выберите бронирование для редактирования!");
                return;
            }

            int bookingId = (int)BookingsGrid.SelectedValue;

            var context = HotelDBEntities.GetContext();

            var booking = context.Бронирования
                .FirstOrDefault(b => b.id_бронирования == bookingId);

            if (booking == null)
            {
                MessageBox.Show("Бронирование не найдено!");
                return;
            }

            if (booking.статус != "Активно")
            {
                MessageBox.Show("Можно редактировать только активные бронирования!");
                return;
            }

            Manager.MainFrame.Navigate(new AddEditBookingPage(bookingId));
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (BookingsGrid.SelectedValue == null)
            {
                MessageBox.Show("Выберите бронирование для отмены!");
                return;
            }

            int bookingId = (int)BookingsGrid.SelectedValue;

            var context = HotelDBEntities.GetContext();

            var booking = context.Бронирования
                .FirstOrDefault(b => b.id_бронирования == bookingId);

            if (booking == null)
            {
                MessageBox.Show("Бронирование не найдено!");
                return;
            }

            if (booking.статус != "Активно")
            {
                MessageBox.Show("Отменить можно только действующее бронирование!");
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Вы действительно хотите отменить это бронирование?",
                "Отмена бронирования",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer == MessageBoxResult.Yes)
            {
                booking.статус = "Отменено";

                context.SaveChanges();

                var mainWindow = Application.Current.MainWindow as MainWindow;

                if (mainWindow != null)
                {
                    mainWindow.UpdateRoomStatuses();
                }

                MessageBox.Show("Бронирование отменено!");

                LoadBookings();
            }
        }
    }
}