using System;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

class Program
{
    static async Task Main(string[] args)
    {
        var smtpHost = "mail.hotixsoft.com";
        var smtpPort = 465;
        var smtpUser = "support@hotixsoft.com";
        var smtpPassword = "a[1%EW$An4_r";
        var fromEmail = "support@hotixsoft.com";
        var fromName = "MyHotix Helpdesk";
        var toEmail = "khalilouerghemmi@gmail.com";

        Console.WriteLine($"Test d'envoi d'email à {toEmail}...");
        Console.WriteLine($"Serveur SMTP: {smtpHost}:{smtpPort}");
        Console.WriteLine();

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromEmail));
            message.To.Add(new MailboxAddress("", toEmail));
            message.Subject = "TEST - Email de confirmation MyHotix";
            
            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = @"
                    <html>
                    <body>
                        <h2>Test d'envoi d'email</h2>
                        <p>Bonjour,</p>
                        <p>Ceci est un email de <strong>TEST</strong> pour vérifier l'envoi des confirmations de réclamation.</p>
                        <p>Si vous recevez cet email, le système d'envoi fonctionne correctement.</p>
                        <br>
                        <p>Cordialement,<br>MyHotix Helpdesk</p>
                    </body>
                    </html>",
                TextBody = "Test d'envoi d'email\n\nBonjour,\n\nCeci est un email de TEST pour vérifier l'envoi des confirmations de réclamation.\n\nCordialement,\nMyHotix Helpdesk"
            };
            
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient
            {
                Timeout = 30000 // 30 seconds
            };

            // Skip certificate validation
            client.ServerCertificateValidationCallback = (_, _, _, _) => true;
            client.CheckCertificateRevocation = false;

            Console.WriteLine("Connexion au serveur SMTP...");
            await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.SslOnConnect);
            Console.WriteLine("✓ Connecté");

            Console.WriteLine("Authentification...");
            await client.AuthenticateAsync(smtpUser, smtpPassword);
            Console.WriteLine("✓ Authentifié");

            Console.WriteLine("Envoi de l'email...");
            await client.SendAsync(message);
            Console.WriteLine("✓ Email envoyé");

            await client.DisconnectAsync(true);
            Console.WriteLine("✓ Déconnecté");

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✅ SUCCESS! Email envoyé avec succès!");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine("Vérifiez votre boîte de réception ET votre dossier SPAM dans Gmail.");
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ ERREUR:");
            Console.WriteLine(ex.Message);
            Console.WriteLine();
            Console.WriteLine("Stack trace:");
            Console.WriteLine(ex.StackTrace);
            Console.ResetColor();
        }
    }
}
