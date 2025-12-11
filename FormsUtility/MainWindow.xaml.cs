using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace FormsUtility
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void TxtInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            DetectInputType();
        }

        private void DetectInputType()
        {
            string input = txtInput.Text.Trim();
            
            if (string.IsNullOrWhiteSpace(input))
            {
                txtDetectedType.Text = "⚡ Auto-detected: Unknown";
                txtDetectedType.Foreground = new SolidColorBrush(Colors.Gray);
                return;
            }

            if (IsValidJson(input))
            {
                txtDetectedType.Text = "⚡ Auto-detected: JSON";
                txtDetectedType.Foreground = new SolidColorBrush(Color.FromRgb(39, 174, 96)); // Green
            }
            else if (IsBase64String(input))
            {
                txtDetectedType.Text = "⚡ Auto-detected: Encrypted";
                txtDetectedType.Foreground = new SolidColorBrush(Color.FromRgb(41, 128, 185)); // Blue
            }
            else
            {
                txtDetectedType.Text = "⚡ Auto-detected: Plain Text";
                txtDetectedType.Foreground = new SolidColorBrush(Color.FromRgb(149, 165, 166)); // Gray
            }
        }

        private bool IsValidJson(string input)
        {
            input = input.Trim();
            if ((input.StartsWith("{") && input.EndsWith("}")) || 
                (input.StartsWith("[") && input.EndsWith("]")))
            {
                try
                {
                    JsonDocument.Parse(input);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
            return false;
        }

        private bool IsBase64String(string input)
        {
            if (string.IsNullOrWhiteSpace(input) || input.Length % 4 != 0)
                return false;

            try
            {
                Convert.FromBase64String(input);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void BtnEncrypt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtInput.Text))
                {
                    ShowStatus("⚠️ Please enter text to encrypt", Colors.Orange);
                    return;
                }

                if (!ValidateKey())
                    return;

                string input = txtInput.Text;
                
                // Validate and format JSON if it's JSON input
                if (IsValidJson(input))
                {
                    // Format JSON for better readability in encrypted form
                    var jsonDoc = JsonDocument.Parse(input);
                    input = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = false });
                }

                string encrypted = Encrypt(input, txtSecretKey.Text);
                txtOutput.Text = encrypted;
                ShowStatus("✅ Successfully encrypted", Color.FromRgb(39, 174, 96));
            }
            catch (Exception ex)
            {
                ShowStatus($"❌ Encryption failed: {ex.Message}", Colors.Red);
                txtOutput.Text = string.Empty;
            }
        }

        private void BtnDecrypt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtInput.Text))
                {
                    ShowStatus("⚠️ Please enter text to decrypt", Colors.Orange);
                    return;
                }

                if (!ValidateKey())
                    return;

                string decrypted = DecryptString(txtInput.Text, txtSecretKey.Text);
                
                // Try to format as JSON if the decrypted string is valid JSON
                if (IsValidJson(decrypted))
                {
                    var jsonDoc = JsonDocument.Parse(decrypted);
                    txtOutput.Text = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
                    ShowStatus("✅ Successfully decrypted and formatted JSON", Color.FromRgb(39, 174, 96));
                }
                else
                {
                    txtOutput.Text = decrypted;
                    ShowStatus("✅ Successfully decrypted", Color.FromRgb(39, 174, 96));
                }
            }
            catch (Exception ex)
            {
                ShowStatus($"❌ Decryption failed: {ex.Message}", Colors.Red);
                txtOutput.Text = string.Empty;
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            txtInput.Text = string.Empty;
            txtOutput.Text = string.Empty;
            ShowStatus("🗑️ Cleared", Color.FromRgb(149, 165, 166));
        }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtOutput.Text))
            {
                Clipboard.SetText(txtOutput.Text);
                ShowStatus("📋 Copied to clipboard", Color.FromRgb(142, 68, 173));
            }
            else
            {
                ShowStatus("⚠️ Nothing to copy", Colors.Orange);
            }
        }

        private bool ValidateKey()
        {
            if (string.IsNullOrWhiteSpace(txtSecretKey.Text))
            {
                ShowStatus("⚠️ Please enter an encryption key", Colors.Orange);
                txtSecretKey.Focus();
                return false;
            }

            if (txtSecretKey.Text.Length != 16)
            {
                ShowStatus("⚠️ Encryption key must be exactly 16 characters", Colors.Orange);
                txtSecretKey.Focus();
                return false;
            }

            return true;
        }

        private void ShowStatus(string message, Color color)
        {
            txtStatus.Text = message;
            txtStatus.Foreground = new SolidColorBrush(color);
        }

        // Encryption/Decryption methods
        private static string Encrypt(string plainText, string secretKey)
        {
            byte[] encrypted;
            using (var aes = GetEncryptionAlgorithm(secretKey))
            {
                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs))
                            sw.Write(plainText);
                        encrypted = ms.ToArray();
                    }
                }
            }
            return Convert.ToBase64String(encrypted);
        }

        private static string DecryptString(string cipherText, string secretKey)
        {
            byte[] buffer = Convert.FromBase64String(cipherText);
            using (MemoryStream memoryStream = new MemoryStream(buffer))
            using (Aes aes = GetEncryptionAlgorithm(secretKey))
            using (ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
            using (CryptoStream cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read))
            using (StreamReader streamReader = new StreamReader(cryptoStream))
            {
                return streamReader.ReadToEnd();
            }
        }

        private static Aes GetEncryptionAlgorithm(string secretKey)
        {
            var secret_key = Encoding.UTF8.GetBytes(secretKey);
            var initialization_vector = Encoding.UTF8.GetBytes(secretKey);
            Aes aes = Aes.Create();
            aes.Key = secret_key;
            aes.IV = initialization_vector;
            return aes;
        }
    }
}