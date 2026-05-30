using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace CRM;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<Client> _clients = [];
    private readonly ICollectionView _clientsView;
    private readonly string _dataFilePath;
    private ContactComment? _editingComment;

    public MainWindow()
    {
        InitializeComponent();

        _dataFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CRM",
            "clients.json");

        LoadClients();
        _clientsView = CollectionViewSource.GetDefaultView(_clients);
        _clientsView.Filter = FilterClient;
        ClientsDataGrid.ItemsSource = _clientsView;
        UpdateRolePermissions();
        UpdateCommentEditButtons();
    }

    private string CurrentRole
    {
        get
        {
            if (RoleComboBox.SelectedItem is ComboBoxItem item && item.Content is string role)
            {
                return role;
            }

            return "Адмін";
        }
    }

    private Client? SelectedClient => ClientsDataGrid.SelectedItem as Client;

    private bool IsAdmin => CurrentRole == "Адмін";

    private void LoadClients()
    {
        if (!File.Exists(_dataFilePath))
        {
            _clients.Add(new Client
            {
                FullName = "Іваненко Марія Петрівна",
                Phone = "+380 67 123 45 67",
                BirthDate = new DateTime(1995, 4, 12),
                Interest = "Консультація та демо продукту",
                LastContact = DateTime.Now.Date.AddHours(10),
                Comments =
                [
                    new ContactComment
                    {
                        Author = "Адмін",
                        CreatedAt = DateTime.Now.AddDays(-1),
                        Text = "Перший дзвінок, клієнт попросив передзвонити завтра."
                    }
                ]
            });

            return;
        }

        try
        {
            var json = File.ReadAllText(_dataFilePath);
            var loadedClients = JsonSerializer.Deserialize<List<Client>>(json) ?? [];

            foreach (var client in loadedClients)
            {
                _clients.Add(client);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося завантажити дані CRM: {ex.Message}", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SaveClients()
    {
        try
        {
            var directory = Path.GetDirectoryName(_dataFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(_clients, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_dataFilePath, json);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося зберегти дані CRM: {ex.Message}", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool FilterClient(object item)
    {
        if (item is not Client client)
        {
            return false;
        }

        var search = SearchTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        return Contains(client.FullName, search)
               || Contains(client.Phone, search)
               || Contains(client.Interest, search)
               || client.Comments.Any(comment => Contains(comment.Text, search));
    }

    private static bool Contains(string? source, string search)
    {
        return source?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true;
    }

    private void ClientsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedClient is null)
        {
            return;
        }

        FillForm(SelectedClient);
    }

    private void FillForm(Client client)
    {
        FullNameTextBox.Text = client.FullName;
        PhoneTextBox.Text = client.Phone;
        BirthDatePicker.SelectedDate = client.BirthDate;
        InterestTextBox.Text = client.Interest;
        LastContactDatePicker.SelectedDate = client.LastContact;
        CommentsListBox.ItemsSource = client.Comments.OrderByDescending(comment => comment.CreatedAt).ToList();
        _editingComment = null;
        CommentsListBox.SelectedItem = null;
        NewCommentTextBox.Clear();
        UpdateCommentEditButtons();
    }

    private Client ReadForm()
    {
        return new Client
        {
            FullName = FullNameTextBox.Text.Trim(),
            Phone = PhoneTextBox.Text.Trim(),
            BirthDate = BirthDatePicker.SelectedDate,
            Interest = InterestTextBox.Text.Trim(),
            LastContact = LastContactDatePicker.SelectedDate,
            Comments = []
        };
    }

    private bool ValidateClient(Client client)
    {
        if (string.IsNullOrWhiteSpace(client.FullName))
        {
            MessageBox.Show("Вкажіть ПІБ клієнта.", "CRM", MessageBoxButton.OK, MessageBoxImage.Information);
            FullNameTextBox.Focus();
            return false;
        }

        if (string.IsNullOrWhiteSpace(client.Phone))
        {
            MessageBox.Show("Вкажіть номер телефону.", "CRM", MessageBoxButton.OK, MessageBoxImage.Information);
            PhoneTextBox.Focus();
            return false;
        }

        return true;
    }

    private void AddClientButton_Click(object sender, RoutedEventArgs e)
    {
        var client = ReadForm();
        if (!ValidateClient(client))
        {
            return;
        }

        var firstComment = NewCommentTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(firstComment))
        {
            client.Comments.Add(new ContactComment
            {
                Author = CurrentRole,
                CreatedAt = DateTime.Now,
                Text = firstComment
            });
            client.LastContact = DateTime.Now;
        }

        _clients.Add(client);
        SaveClients();
        _clientsView.Refresh();
        ClientsDataGrid.SelectedItem = client;
    }

    private void SaveClientButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsAdmin)
        {
            MessageBox.Show("Менеджер не може редагувати картку клієнта.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (SelectedClient is null)
        {
            MessageBox.Show("Оберіть клієнта для редагування.", "CRM", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var updatedClient = ReadForm();
        if (!ValidateClient(updatedClient))
        {
            return;
        }

        SelectedClient.FullName = updatedClient.FullName;
        SelectedClient.Phone = updatedClient.Phone;
        SelectedClient.BirthDate = updatedClient.BirthDate;
        SelectedClient.Interest = updatedClient.Interest;
        SelectedClient.LastContact = updatedClient.LastContact;

        SaveClients();
        _clientsView.Refresh();
        FillForm(SelectedClient);
    }

    private void DeleteClientButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsAdmin)
        {
            MessageBox.Show("Менеджер не може видаляти клієнтів.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (SelectedClient is null)
        {
            MessageBox.Show("Оберіть клієнта для видалення.", "CRM", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show($"Видалити клієнта {SelectedClient.FullName}?", "CRM",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        _clients.Remove(SelectedClient);
        SaveClients();
        ClearForm();
    }

    private void AddCommentButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedClient is null)
        {
            MessageBox.Show("Оберіть клієнта, щоб додати коментар.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var commentText = NewCommentTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(commentText))
        {
            MessageBox.Show("Напишіть коментар про звернення.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            NewCommentTextBox.Focus();
            return;
        }

        SelectedClient.Comments.Add(new ContactComment
        {
            Author = CurrentRole,
            CreatedAt = DateTime.Now,
            Text = commentText
        });
        SelectedClient.LastContact = DateTime.Now;

        SaveClients();
        _clientsView.Refresh();
        FillForm(SelectedClient);
    }

    private void SaveCommentButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsAdmin)
        {
            MessageBox.Show("Менеджер не може редагувати старі коментарі.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (SelectedClient is null || _editingComment is null)
        {
            MessageBox.Show("Оберіть коментар для редагування.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var commentText = NewCommentTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(commentText))
        {
            MessageBox.Show("Коментар не може бути порожнім.", "CRM",
                MessageBoxButton.OK, MessageBoxImage.Information);
            NewCommentTextBox.Focus();
            return;
        }

        _editingComment.Text = commentText;
        _editingComment.Author = CurrentRole;
        _editingComment.CreatedAt = DateTime.Now;
        SelectedClient.LastContact = DateTime.Now;

        SaveClients();
        _clientsView.Refresh();
        FillForm(SelectedClient);
    }

    private void CancelCommentEditButton_Click(object sender, RoutedEventArgs e)
    {
        _editingComment = null;
        CommentsListBox.SelectedItem = null;
        NewCommentTextBox.Clear();
        UpdateCommentEditButtons();
    }

    private void ClearFormButton_Click(object sender, RoutedEventArgs e)
    {
        ClientsDataGrid.SelectedItem = null;
        ClearForm();
    }

    private void ClearForm()
    {
        FullNameTextBox.Clear();
        PhoneTextBox.Clear();
        BirthDatePicker.SelectedDate = null;
        InterestTextBox.Clear();
        LastContactDatePicker.SelectedDate = null;
        CommentsListBox.ItemsSource = null;
        NewCommentTextBox.Clear();
        _editingComment = null;
        UpdateCommentEditButtons();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _clientsView?.Refresh();
    }

    private void RoleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateRolePermissions();
        UpdateCommentEditButtons();
    }

    private void CommentsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _editingComment = CommentsListBox.SelectedItem as ContactComment;

        if (_editingComment is not null && IsAdmin)
        {
            NewCommentTextBox.Text = _editingComment.Text;
        }
        else if (_editingComment is not null)
        {
            NewCommentTextBox.Clear();
        }

        UpdateCommentEditButtons();
    }

    private void UpdateRolePermissions()
    {
        if (DeleteClientButton is null)
        {
            return;
        }

        SaveClientButton.IsEnabled = IsAdmin;
        SaveClientButton.ToolTip = IsAdmin
            ? "Адмін може редагувати картку клієнта"
            : "Менеджер може додавати клієнтів і коментарі, але не редагувати картку";

        DeleteClientButton.IsEnabled = IsAdmin;
        DeleteClientButton.ToolTip = IsAdmin
            ? "Адмін може видаляти клієнтів"
            : "Менеджер не може видаляти клієнтів";
    }

    private void UpdateCommentEditButtons()
    {
        if (SaveCommentButton is null || CancelCommentEditButton is null)
        {
            return;
        }

        var isEditing = _editingComment is not null;
        SaveCommentButton.IsEnabled = isEditing && IsAdmin;
        CancelCommentEditButton.IsEnabled = isEditing;
        SaveCommentButton.ToolTip = IsAdmin
            ? "Зберегти зміни у вибраному коментарі"
            : "Менеджер не може редагувати старі коментарі";
    }
}

public sealed class Client
{
    public string FullName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public DateTime? BirthDate { get; set; }

    public string Interest { get; set; } = string.Empty;

    public DateTime? LastContact { get; set; }

    public List<ContactComment> Comments { get; set; } = [];
}

public sealed class ContactComment
{
    public string Author { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string Text { get; set; } = string.Empty;

    public string Header => $"{CreatedAt:dd.MM.yyyy HH:mm} - {Author}";
}
