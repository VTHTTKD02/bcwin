using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ToDoListApp.Api.Services
{
    public class FcmService
    {
        public FcmService()
        {
            // Khởi tạo Firebase bằng key tải về
            if (FirebaseApp.DefaultInstance == null)
            {
                // Đảm bảo file firebase-key.json nằm đúng chỗ (thư mục gốc dự án)
                FirebaseApp.Create(new AppOptions()
                {
                    Credential = GoogleCredential.FromFile("firebase-key.json")
                });
            }
        }

        public async Task SendNotification(string token, string title, string body)
        {
            if (string.IsNullOrEmpty(token)) return; // Không gửi nếu token null

            var message = new Message()
            {
                Token = token,
                Notification = new Notification()
                {
                    Title = title,
                    Body = body
                },
                // Data để App có thể xử lý khi user click vào thông báo (ví dụ: mở đúng Task)
                Data = new Dictionary<string, string>() { { "click_action", "FLUTTER_NOTIFICATION_CLICK" } }
            };

            try
            {
                var response = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine($"Gửi Firebase thành công: {response}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Lỗi gửi Firebase: " + ex.Message);
            }
        }
    }
}