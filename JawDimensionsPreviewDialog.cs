using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace EspritSolidFixture
{
    internal sealed class JawDimensionsDialog : Form
    {
        private readonly WebView2 _web = new WebView2();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        public JawDefinition Definition { get; private set; }

        public JawDimensionsDialog()
        {
            Text = Localization.T("Crear garra por dimensiones");
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(920, 620);
            ClientSize = new Size(1080, 700);
            BackColor = Color.FromArgb(238, 242, 244);
            Controls.Add(new ElementHost { Dock = DockStyle.Fill, Child = _web });
            Shown += async (_, __) =>
            {
                try
                {
                    string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EspritSolidFixture", "WebView2");
                    Directory.CreateDirectory(data);
                    CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, data);
                    await _web.EnsureCoreWebView2Async(environment);
                    string viewer = Path.Combine(Path.GetDirectoryName(typeof(JawDimensionsDialog).Assembly.Location), "JawViewer");
                    _web.CoreWebView2.SetVirtualHostNameToFolderMapping("jaw.local", viewer, CoreWebView2HostResourceAccessKind.Allow);
                    _web.CoreWebView2.WebMessageReceived += MessageReceived;
                    _web.CoreWebView2.Navigate("https://jaw.local/dimensions.html?v=20261202-5");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Localization.T("No se pudo abrir la vista previa 3D:\r\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    DialogResult = DialogResult.Cancel;
                }
            };
        }

        private void MessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var message = _json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson);
                string type = message.TryGetValue("type", out object value) ? Convert.ToString(value) : "";
                if (type == "cancel") DialogResult = DialogResult.Cancel;
                else if (type == "confirm")
                {
                    Definition = new JawDefinition
                    {
                        Name = Convert.ToString(message["name"]).Trim(),
                        Width = Convert.ToDouble(message["width"], System.Globalization.CultureInfo.InvariantCulture),
                        Length = Convert.ToDouble(message["length"], System.Globalization.CultureInfo.InvariantCulture),
                        Height = Convert.ToDouble(message["height"], System.Globalization.CultureInfo.InvariantCulture),
                        Step = Convert.ToDouble(message["step"], System.Globalization.CultureInfo.InvariantCulture),
                        LevelCount = Convert.ToInt32(message["levels"], System.Globalization.CultureInfo.InvariantCulture),
                        FrontRadius = Convert.ToDouble(message["radius"], System.Globalization.CultureInfo.InvariantCulture),
                        FrontOnHighStep = string.Equals(Convert.ToString(message["front"]), "high", StringComparison.OrdinalIgnoreCase)
                    };
                    if (string.IsNullOrWhiteSpace(Definition.Name) || Definition.Width <= 0 || Definition.Length <= 0 || Definition.Height <= 0 || Definition.Step <= 0 || Definition.LevelCount < 1 || (Definition.LevelCount - 1) * Definition.Step >= Definition.Height || Definition.FrontRadius < 0)
                        throw new InvalidDataException(Localization.T("Revise el nombre y las dimensiones de la garra."));
                    DialogResult = DialogResult.OK;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Localization.T("No se pudieron aplicar las dimensiones:\r\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
