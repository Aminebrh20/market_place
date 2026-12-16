using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Data;
using market_place.Services;

namespace market_place.Forms
{
    /// <summary>Discussion entre l'utilisateur connecté et un autre utilisateur à propos d'une annonce.</summary>
    public class ConversationForm : Form
    {
        private readonly MessageRepository messages = new MessageRepository();
        private readonly int listingId;
        private readonly int otherUserId;

        private readonly RichTextBox history = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            BorderStyle = BorderStyle.None
        };
        private readonly TextBox txtMessage = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 1000 };

        public ConversationForm(int listingId, string listingTitle, int otherUserId, string otherUserName)
        {
            this.listingId = listingId;
            this.otherUserId = otherUserId;

            Ui.ApplyForm(this, "Discussion avec " + otherUserName + " - " + listingTitle, 560, 520);
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(420, 360);

            var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Ui.Primary };
            var lbl = Ui.Label(otherUserName + "  ·  " + listingTitle, Ui.SubtitleFont, Color.White);
            lbl.Location = new Point(12, 10);
            header.Controls.Add(lbl);

            var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 80, ColumnCount = 2, Padding = new Padding(8) };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var btnSend = Ui.Button("Envoyer", true);
            btnSend.Anchor = AnchorStyles.Right;
            btnSend.Click += OnSend;
            bottom.Controls.Add(txtMessage, 0, 0);
            bottom.Controls.Add(btnSend, 1, 0);

            var refresh = new Timer { Interval = 5000 };
            refresh.Tick += (s, e) => LoadMessages();
            refresh.Start();
            FormClosed += (s, e) => refresh.Dispose();

            Controls.Add(history);
            Controls.Add(bottom);
            Controls.Add(header);

            Load += (s, e) => LoadMessages();
        }

        private int lastCount = -1;

        private void LoadMessages()
        {
            try
            {
                int me = AuthService.CurrentUser.Id;
                var list = messages.GetThread(listingId, me, otherUserId);
                messages.MarkThreadRead(listingId, me, otherUserId);
                if (list.Count == lastCount) return;
                lastCount = list.Count;

                history.Clear();
                if (list.Count == 0)
                {
                    AppendLine("Aucun message pour l'instant. Écrivez le premier !", Ui.Muted, FontStyle.Italic);
                }
                foreach (var m in list)
                {
                    bool mine = m.SenderId == me;
                    AppendLine((mine ? "Vous" : m.SenderName) + "  ·  " + m.SentAt.ToString("dd/MM HH:mm"),
                               mine ? Ui.Primary : Ui.Accent, FontStyle.Bold);
                    AppendLine(m.Body + "\n", Color.Black, FontStyle.Regular);
                }
                history.SelectionStart = history.TextLength;
                history.ScrollToCaret();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void AppendLine(string text, Color color, FontStyle style)
        {
            history.SelectionStart = history.TextLength;
            history.SelectionColor = color;
            history.SelectionFont = new Font(Ui.BaseFont, style);
            history.AppendText(text + "\n");
        }

        private void OnSend(object sender, EventArgs e)
        {
            string body = txtMessage.Text.Trim();
            if (body.Length == 0) return;
            try
            {
                messages.Send(listingId, AuthService.CurrentUser.Id, otherUserId, body);
                txtMessage.Clear();
                LoadMessages();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }
    }
}
