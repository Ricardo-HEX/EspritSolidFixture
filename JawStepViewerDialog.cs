using System;
using System.Collections.Generic;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace EspritSolidFixture
{
    internal sealed class JawStepPlacement
    {
        public double[] Matrix { get; set; }
        public double[] Origin { get; set; }
    }

    internal sealed class JawStepViewerDialog : Form
    {
        private readonly string _stepPath;
        private readonly WebView2 _web = new WebView2();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public JawStepPlacement Placement { get; private set; }

        private JawStepViewerDialog(string stepPath)
        {
            _stepPath = stepPath;
            Text = Localization.T("Definir montaje de la garra");
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(920, 640);
            ClientSize = new Size(1120, 760);
            BackColor = Color.FromArgb(238, 242, 244);
            var host = new ElementHost { Dock = DockStyle.Fill, Child = _web };
            Controls.Add(host);
            Shown += async (_, __) =>
            {
                try
                {
                    string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EspritSolidFixture", "WebView2");
                    Directory.CreateDirectory(data);
                    CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, data);
                    await _web.EnsureCoreWebView2Async(environment);
                    string viewer = Path.Combine(Path.GetDirectoryName(typeof(JawStepViewerDialog).Assembly.Location), "JawViewer");
                    _web.CoreWebView2.SetVirtualHostNameToFolderMapping("jaw.local", viewer, CoreWebView2HostResourceAccessKind.Allow);
                    _web.CoreWebView2.SetVirtualHostNameToFolderMapping("jaw-step.local", Path.GetDirectoryName(_stepPath), CoreWebView2HostResourceAccessKind.Allow);
                    _web.CoreWebView2.WebMessageReceived += MessageReceived;
                    _web.CoreWebView2.Navigate("https://jaw.local/index.html?v=20261202-2");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Localization.T("No se pudo abrir el visor 3D:\r\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            if (type == "ready")
            {
                string payload = _json.Serialize(new { type = "load", name = Path.GetFileName(_stepPath), url = "https://jaw-step.local/" + Uri.EscapeDataString(Path.GetFileName(_stepPath)) });
                _web.CoreWebView2.PostWebMessageAsJson(payload);
            }
            else if (type == "cancel") DialogResult = DialogResult.Cancel;
            else if (type == "confirm")
            {
                Placement = new JawStepPlacement
                {
                    Matrix = ConvertArray(message["matrix"]),
                    Origin = ConvertArray(message["origin"])
                };
                if (Placement.Matrix.Length != 9 || Placement.Origin.Length != 3)
                    throw new InvalidDataException("La referencia seleccionada no es válida.");
                DialogResult = DialogResult.OK;
            }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Localization.T("No se pudo aplicar la referencia seleccionada:\r\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static double[] ConvertArray(object value)
        {
            var values = new List<double>();
            var source = value as IEnumerable;
            if (source == null) return values.ToArray();
            foreach (object item in source) values.Add(Convert.ToDouble(item, System.Globalization.CultureInfo.InvariantCulture));
            return values.ToArray();
        }

        public static JawStepPlacement Select(IWin32Window owner, string stepPath)
        {
            using (var dialog = new JawStepViewerDialog(stepPath))
                return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Placement : null;
        }
    }
}
