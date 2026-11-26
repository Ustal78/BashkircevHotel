using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Hotel
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer statusTimer;

        public MainWindow()
        {
            InitializeComponent();

            Manager.MainFrame = MainFrame;

            // проверка даты
            UpdateRoomStatuses();

            MainFrame.Navigate(new RoomsPage());

            statusTimer = new DispatcherTimer();
            statusTimer.Interval = TimeSpan.FromMinutes(1);
            statusTimer.Tick += StatusTimer_Tick;
            statusTimer.Start();

            Closed += (sender, e) => statusTimer.Stop();
        }

        public void UpdateRoomStatuses()
        {
            var context = HotelDBEntities.GetContext();

            DateTime today = DateTime.Today;

            var bookings = context.Бронирования.ToList();
            var rooms = context.Номера.ToList();

            foreach (var booking in bookings)
            {
                if (booking.статус == "Активно" &&
                    booking.дата_выезда.Date < today)
                {
                    booking.статус = "Завершено";
                }
            }

            foreach (var room in rooms)
            {
                if (room.статус == "На уборке")
                {
                    continue;
                }

                var activeBookings = bookings.Where(b =>
                    b.id_номера == room.id_номера &&
                    b.статус == "Активно" &&
                    b.дата_выезда.Date >= today).ToList();

                bool hasCurrentBooking = activeBookings.Any(b =>
                    b.дата_заезда.Date <= today);

                bool hasFutureBooking = activeBookings.Any(b =>
                    b.дата_заезда.Date > today);

                if (hasCurrentBooking)
                {
                    room.статус = "Занят";
                }
                else if (hasFutureBooking)
                {
                    room.статус = "Забронирован";
                }
                else
                {
                    room.статус = "Свободен";
                }
            }

            context.SaveChanges();
        }

        private void StatusTimer_Tick(object sender, EventArgs e)
        {
            UpdateRoomStatuses();

            var roomsPage = MainFrame.Content as RoomsPage;

            if (roomsPage != null)
            {
                roomsPage.RefreshRooms();
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.GoBack();
        }

        private void MainFrame_ContentRendered(object sender, EventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                BtnBack.Visibility = Visibility.Visible;
            }
            else
            {
                BtnBack.Visibility = Visibility.Hidden;
            }
        }
    }
}