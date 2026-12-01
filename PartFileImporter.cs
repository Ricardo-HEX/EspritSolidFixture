using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace EspritSolidFixture
{
    internal static class PartFileImporter
    {
        private const string CadFilter =
            "Archivos CAD compatibles|*.x_t;*.x_b;*.step;*.stp;*.iges;*.igs;*.sat;*.sldprt;*.prt;*.jt;*.stl|Todos los archivos (*.*)|*.*";

        public static IReadOnlyList<Esprit.Solid> Import(Esprit.Application app,
            IWin32Window owner)
        {
            using (var dialog = new OpenFileDialog
            {
                Title = Localization.T("Seleccionar archivo de pieza"),
                Filter = Localization.T(CadFilter),
                CheckFileExists = true,
                CheckPathExists = true,
                Multiselect = false,
                RestoreDirectory = true
            })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return null;

                Esprit.Document document = (Esprit.Document)app.Document;
                var existingKeys = new HashSet<string>();
                for (int index = 1; index <= document.Solids.Count; index++)
                    existingKeys.Add(Convert.ToString(document.Solids[index].Key));

                try
                {
                    document.MergeFile2(dialog.FileName, false);
                    document.Refresh();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner,
                        Localization.T("No se pudo importar el archivo de pieza:\r\n") +
                        Localization.T(ex.Message),
                        Localization.T("Preparación de utillaje"), MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return null;
                }

                var imported = new List<Esprit.Solid>();
                for (int index = 1; index <= document.Solids.Count; index++)
                {
                    Esprit.Solid solid = document.Solids[index];
                    if (!existingKeys.Contains(Convert.ToString(solid.Key))) imported.Add(solid);
                }

                if (imported.Count > 0) return imported;
                MessageBox.Show(owner,
                    Localization.T("El archivo seleccionado no contiene ningún sólido válido."),
                    Localization.T("Preparación de utillaje"), MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return null;
            }
        }
    }
}
