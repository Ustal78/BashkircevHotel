using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class AddEditBookingPage : Page
    {
        private int? bookingId;

        public AddEditBookingPage(int? id = null)
        {
            InitializeComponent();

            bookingId = id;

            LoadData();

            if (bookingId.HasValue)
            {
                PageTitle.Text = "Редактирование бронирования";
                LoadBooking();
            }
            else
            {
                PageTitle.Text = "Добавление бронирования";

                CheckInPicker.SelectedDate = DateTime.Today;
                CheckOutPicker.SelectedDate = DateTime.Today.AddDays(1);

                StatusBox.SelectedIndex = 0;
            }
        }

        // Загружаем клиентов и номера
        private void LoadData()
        {
            var context = HotelDBEntities.GetContext();

            var clients = context.Клиенты.ToList();

            foreach (var client in clients)
            {
                ClientBox.Items.Add(new ComboBoxItem
                {
                    Content = client.фамилия + " " +
                              client.имя + " " +
                              (client.отчество ?? ""),
                    Tag = client.id_клиента
                });
            }

            var rooms = context.Номера.ToList();

            foreach (var room in rooms)
            {
                RoomBox.Items.Add(new ComboBoxItem
                {
                    Content = "№ " + room.номер +
                              " — " + room.тип_номера +
                              " (мест: " + room.вместимость + ")",
                    Tag = room.id_номера
                });
            }
        }

        private void LoadBooking()
        {
            var context = HotelDBEntities.GetContext();

            var booking = context.Бронирования
                .FirstOrDefault(b => b.id_бронирования == bookingId.Value);

            if (booking == null)
            {
                MessageBox.Show("Бронирование не найдено!");
                Manager.MainFrame.GoBack();
                return;
            }

            CheckInPicker.SelectedDate = booking.дата_заезда;
            CheckOutPicker.SelectedDate = booking.дата_выезда;
            GuestsBox.Text = booking.количество_гостей.ToString();

            foreach (ComboBoxItem item in ClientBox.Items)
            {
                if ((int)item.Tag == booking.id_клиента)
                {
                    ClientBox.SelectedItem = item;
                    break;
                }
            }

            foreach (ComboBoxItem item in RoomBox.Items)
            {
                if ((int)item.Tag == booking.id_номера)
                {
                    RoomBox.SelectedItem = item;
                    break;
                }
            }

            foreach (ComboBoxItem item in StatusBox.Items)
            {
                if (item.Content.ToString() == booking.статус)
                {
                    StatusBox.SelectedItem = item;
                    break;
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ClientBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента!");
                return;
            }

            if (RoomBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите номер!");
                return;
            }

            // даты
            if (CheckInPicker.SelectedDate == null ||
                CheckOutPicker.SelectedDate == null)
            {
                MessageBox.Show("Укажите даты заезда и выезда!");
                return;
            }

            DateTime checkIn = CheckInPicker.SelectedDate.Value.Date;
            DateTime checkOut = CheckOutPicker.SelectedDate.Value.Date;

            if (checkOut <= checkIn)
            {
                MessageBox.Show("Дата выезда должна быть позже даты заезда!");
                return;
            }

            if (!bookingId.HasValue && checkIn < DateTime.Today)
            {
                MessageBox.Show("Нельзя создать бронирование на прошедшую дату!");
                return;
            }

            if (!int.TryParse(GuestsBox.Text, out int guests) || guests <= 0)
            {
                MessageBox.Show("Введите корректное количество гостей!");
                return;
            }

            int clientId = (int)((ComboBoxItem)ClientBox.SelectedItem).Tag;
            int roomId = (int)((ComboBoxItem)RoomBox.SelectedItem).Tag;

            string status = ((ComboBoxItem)StatusBox.SelectedItem).Content.ToString();

            if (status == "Активно" && CheckOutPicker.SelectedDate.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Нельзя создать активное бронирование с прошедшей датой выезда!");
                return;
            }

            var context = HotelDBEntities.GetContext();

            var room = context.Номера
                .FirstOrDefault(r => r.id_номера == roomId);

            if (room == null)
            {
                MessageBox.Show("Выбранный номер не найден!");
                return;
            }

            if (guests > room.вместимость)
            {
                MessageBox.Show(
                    "В выбранном номере помещается максимум " +
                    room.вместимость + " человек!");

                return;
            }

            if (room.статус == "На уборке")
            {
                MessageBox.Show("Этот номер сейчас находится на уборке!");
                return;
            }

            bool hasOverlap = context.Бронирования.Any(b =>
                b.id_номера == roomId &&
                b.статус == "Активно" &&
                b.дата_заезда < checkOut &&
                b.дата_выезда > checkIn &&
                (!bookingId.HasValue ||
                 b.id_бронирования != bookingId.Value));

            if (status == "Активно" && hasOverlap)
            {
                MessageBox.Show(
                    "Этот номер уже забронирован на выбранные даты!");

                return;
            }

            Бронирования booking;

            if (bookingId.HasValue)
            {
                booking = context.Бронирования
                    .FirstOrDefault(b =>
                        b.id_бронирования == bookingId.Value);

                if (booking == null)
                {
                    MessageBox.Show("Бронирование не найдено!");
                    return;
                }
            }
            else
            {
                booking = new Бронирования();
                context.Бронирования.Add(booking);
            }

            // Записываем данные
            booking.id_клиента = clientId;
            booking.id_номера = roomId;
            booking.дата_заезда = checkIn;
            booking.дата_выезда = checkOut;
            booking.количество_гостей = guests;
            booking.статус = status;

            try
            {
                context.SaveChanges();

                // Обновляем статусы номеров
                var mainWindow = Application.Current.MainWindow as MainWindow;

                if (mainWindow != null)
                {
                    mainWindow.UpdateRoomStatuses();
                }

                MessageBox.Show("Бронирование успешно сохранено!");

                Manager.MainFrame.Navigate(new BookingsPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить бронирование:\n" + ex.Message);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.GoBack();
        }
    }
}