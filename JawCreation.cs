using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Linq;

namespace EspritSolidFixture
{
    internal sealed class JawDefinition
    {
        public string Name { get; set; } = "Garra_parametrica";
        public double Width { get; set; } = 30;
        public double Length { get; set; } = 60;
        public double Height { get; set; } = 25;
        public double Step { get; set; } = 5;
        public int LevelCount { get; set; } = 2;
        public double FrontRadius { get; set; }
        public bool FrontOnHighStep { get; set; }
    }

    internal sealed class LegacyJawDimensionsDialog : Form
    {
        private readonly TextBox _name = new TextBox { Text = "Garra_parametrica" };
        private readonly NumericUpDown _width = Number(30);
        private readonly NumericUpDown _length = Number(60);
        private readonly NumericUpDown _height = Number(25);
        private readonly NumericUpDown _step = Number(5);

        public JawDefinition Definition => new JawDefinition
        {
            Name = _name.Text.Trim(), Width = (double)_width.Value,
            Length = (double)_length.Value, Height = (double)_height.Value,
            Step = (double)_step.Value
        };

        public LegacyJawDimensionsDialog()
        {
            Text = Localization.T("Crear garra por dimensiones");
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(390, 285);
            MinimizeBox = MaximizeBox = false;
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            Add(grid, "Nombre", _name); Add(grid, "Ancho Y (mm)", _width);
            Add(grid, "Largo X (mm)", _length); Add(grid, "Alto Z (mm)", _height);
            Add(grid, "Escalón (mm)", _step);
            var note = new Label { AutoSize = true, Text = Localization.T("Origen: centro de la base · Z arriba · X hacia atrás"), ForeColor = Color.FromArgb(70, 80, 86) };
            grid.Controls.Add(note, 0, 5); grid.SetColumnSpan(note, 2);
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
            var ok = new Button { Text = Localization.T("Crear y añadir"), DialogResult = DialogResult.OK, AutoSize = true };
            var cancel = new Button { Text = Localization.T("Cancelar"), DialogResult = DialogResult.Cancel, AutoSize = true };
            buttons.Controls.Add(ok); buttons.Controls.Add(cancel);
            grid.Controls.Add(buttons, 0, 6); grid.SetColumnSpan(buttons, 2);
            Controls.Add(grid); AcceptButton = ok; CancelButton = cancel;
        }

        private static NumericUpDown Number(decimal value) => new NumericUpDown
        { Minimum = 0.1M, Maximum = 10000, DecimalPlaces = 2, Value = value, Dock = DockStyle.Fill };
        private static void Add(TableLayoutPanel grid, string label, Control control)
        { int row = grid.RowCount++; grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); grid.Controls.Add(new Label { Text = Localization.T(label), AutoSize = true, Anchor = AnchorStyles.Left }, 0, row); control.Dock = DockStyle.Fill; grid.Controls.Add(control, 1, row); }
    }

    internal static class JawGdmlExporter
    {
        private sealed class ExportOptions
        {
            public string Name;
            public bool AutoOrient;
            public Orientation ExplicitOrientation;
            public double[] ExplicitOrigin;
        }
        private const string CadFilter = "Archivos STEP|*.step;*.stp";

        public static string ImportAndExport(Esprit.Application app, IWin32Window owner)
        {
            using (var open = new OpenFileDialog { Title = Localization.T("Seleccionar modelo 3D de la garra"), Filter = Localization.T(CadFilter), CheckFileExists = true, RestoreDirectory = true })
            {
                if (open.ShowDialog(owner) != DialogResult.OK) return null;
                JawStepPlacement placement = JawStepViewerDialog.Select(owner, open.FileName);
                if (placement == null) return null;
                Esprit.Document document = (Esprit.Document)app.Document;
                int solidCountBefore = document.Solids.Count;
                int graphicCountBefore = document.GraphicsCollection.Count;
                var newSolids = new List<Esprit.Solid>();
                var newGraphics = new List<Esprit.IGraphicObject>();
                Esprit.STLFile stlOptions = null;
                bool previousSewFaces = false;
                try
                {
                    if (string.Equals(Path.GetExtension(open.FileName), ".stl", StringComparison.OrdinalIgnoreCase))
                    {
                        stlOptions = app.Configuration.STLFile;
                        previousSewFaces = stlOptions.SewFaces;
                        stlOptions.SewFaces = true;
                    }
                    document.MergeFile2(open.FileName, false); document.Refresh();
                    for (int i = solidCountBefore + 1; i <= document.Solids.Count; i++)
                        newSolids.Add(document.Solids[i]);
                    for (int i = graphicCountBefore + 1; i <= document.GraphicsCollection.Count; i++)
                    {
                        try
                        {
                            Esprit.IGraphicObject item = document.GraphicsCollection[i] as Esprit.IGraphicObject;
                            if (item != null) newGraphics.Add(item);
                        }
                        catch { }
                    }
                    string suggested = SafeName(Path.GetFileNameWithoutExtension(open.FileName));
                    if (newSolids.Count > 0)
                    {
                        ExportOptions options = PromptOptions(owner, suggested);
                        if (options == null) return null;
                        options.AutoOrient = false;
                        options.ExplicitOrientation = Orientation.FromFlat(placement.Matrix);
                        options.ExplicitOrigin = placement.Origin;
                        string path = PrepareAutomaticPath(document, owner, options.Name);
                        if (path == null) return null;
                        Export(document, newSolids.Cast<Esprit.IGraphicObject>(), BoundsOf(newSolids), path, options);
                        return path;
                    }
                    Esprit.IGraphicObject stl = newGraphics.FirstOrDefault(item => item.GraphicObjectType == EspritConstants.espGraphicObjectType.espSTL_Model);
                    if (stl != null)
                    {
                        DialogResult proceed = MessageBox.Show(owner,
                            Localization.T("El STL no forma un volumen cerrado que ESPRIT pueda coser como sólido.\r\n\r\n¿Desea crear el GDML directamente desde la malla de todas formas?"),
                            Localization.T("Crear garras"), MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                        return proceed == DialogResult.Yes
                            ? ChooseAndExportGraphic(document, stl,
                                ReadStlBounds(open.FileName), owner, suggested)
                            : null;
                    }
                    MessageBox.Show(owner, Localization.T("El archivo seleccionado no contiene geometría válida para una garra."), Localization.T("Crear garras"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }
                catch (Exception ex) { MessageBox.Show(owner, Localization.T("No se pudo importar la garra:\r\n") + ex.Message, Localization.T("Crear garras"), MessageBoxButtons.OK, MessageBoxIcon.Error); return null; }
                finally
                {
                    if (stlOptions != null) try { stlOptions.SewFaces = previousSewFaces; } catch { }
                    for (int i = document.Solids.Count; i > solidCountBefore; i--) try { document.Solids.Remove(i); } catch { }
                    for (int i = document.GraphicsCollection.Count; i > graphicCountBefore; i--) try { document.GraphicsCollection.Remove(i); } catch { }
                    document.Group.Clear(); document.Refresh();
                }
            }
        }

        public static string ChooseAndExport(Esprit.Document document, Esprit.Solid solid,
            IWin32Window owner, string suggestedName, bool askName = true)
        { return ChooseAndExport(document, solid, owner, suggestedName, askName, null); }

        private static string ChooseAndExport(Esprit.Document document, Esprit.Solid solid,
            IWin32Window owner, string suggestedName, bool askName, B geometryInfo)
        {
            ExportOptions options = askName ? PromptOptions(owner, suggestedName) : new ExportOptions { Name = suggestedName, AutoOrient = false };
            if (options == null) return null;
            string path = PrepareAutomaticPath(document, owner, options.Name);
            if (path == null) return null;
            Export(document, solid, geometryInfo ?? BoundsOf(solid), path, options);
            return path;
        }

        private static string ChooseAndExportGraphic(Esprit.Document document,
            Esprit.IGraphicObject graphic, B bounds, IWin32Window owner, string suggestedName,
            bool askName = true)
        {
            ExportOptions options = askName ? PromptOptions(owner, suggestedName) : new ExportOptions { Name = suggestedName, AutoOrient = false };
            if (options == null) return null;
            string path = PrepareAutomaticPath(document, owner, options.Name);
            if (path == null) return null;
            Export(document, graphic, bounds, path, options);
            return path;
        }

        public static string CreateParametric(Esprit.Document document, JawDefinition definition,
            IWin32Window owner)
        {
            if ((definition.LevelCount - 1) * definition.Step >= definition.Height) { MessageBox.Show(owner, Localization.T("La suma de los escalones debe ser menor que la altura.")); return null; }
            double frontSpan = definition.Width;
            double jawDepth = definition.Length;
            if (definition.FrontRadius > 0 && definition.FrontRadius < frontSpan / 2) { MessageBox.Show(owner, Localization.T("El radio frontal debe ser al menos la mitad del ancho de la cara elegida.")); return null; }
            if (definition.FrontRadius > 0 && definition.FrontRadius - Math.Sqrt(definition.FrontRadius * definition.FrontRadius - frontSpan * frontSpan / 4) >= jawDepth / definition.LevelCount * .95) { MessageBox.Show(owner, Localization.T("El radio frontal es demasiado pequeño para la longitud del primer nivel.")); return null; }
            string temp = Path.Combine(Path.GetTempPath(), "EspritJaw_" + Guid.NewGuid().ToString("N") + ".stl");
            Esprit.Solid created = null;
            Esprit.STLFile stlOptions = null;
            bool previousSewFaces = false;
            int graphicCountBefore = document.GraphicsCollection.Count;
            try
            {
                File.WriteAllText(temp, BuildStl(definition), Encoding.ASCII);
                int solidCountBefore = document.Solids.Count;
                stlOptions = document.Application.Configuration.STLFile;
                previousSewFaces = stlOptions.SewFaces;
                stlOptions.SewFaces = true;
                document.MergeFile2(temp, false); document.Refresh();
                if (document.Solids.Count > solidCountBefore) created = document.Solids[solidCountBefore + 1];
                if (created != null) return ChooseAndExport(document, created, owner, definition.Name, false);
                Esprit.IGraphicObject mesh = null;
                if (document.GraphicsCollection.Count > graphicCountBefore)
                    try { mesh = document.GraphicsCollection[graphicCountBefore + 1] as Esprit.IGraphicObject; } catch { }
                if (mesh == null) throw new InvalidDataException("ESPRIT no creó geometría desde la definición paramétrica.");
                return ChooseAndExportGraphic(document, mesh, ReadStlBounds(temp), owner,
                    definition.Name, false);
            }
            catch (Exception ex) { MessageBox.Show(owner, Localization.T("No se pudo crear la garra:\r\n") + ex.Message, Localization.T("Crear garras"), MessageBoxButtons.OK, MessageBoxIcon.Error); return null; }
            finally { if (stlOptions != null) try { stlOptions.SewFaces = previousSewFaces; } catch { } try { if (created != null) document.Solids.Remove(created); } catch { } for (int i = document.GraphicsCollection.Count; i > graphicCountBefore; i--) try { document.GraphicsCollection.Remove(i); } catch { } try { File.Delete(temp); } catch { } document.Refresh(); }
        }

        private static void Export(Esprit.Document document, Esprit.IGraphicObject geometry, B b, string path, ExportOptions options)
        { Export(document, new[] { geometry }, b, path, options); }

        private static void Export(Esprit.Document document, IEnumerable<Esprit.IGraphicObject> geometries, B b, string path, ExportOptions options)
        {
            document.Group.Clear(); foreach (Esprit.IGraphicObject geometry in geometries) document.Group.Add(geometry);
            try { document.SaveAsGDML(path, EspritConstants.espFileType.espFileTypeFixtures); }
            finally { document.Group.Clear(); }
            XDocument x = XDocument.Load(path, LoadOptions.PreserveWhitespace);
            XElement fixture = x.Descendants("Fixture").FirstOrDefault();
            if (fixture == null) throw new InvalidDataException("El GDML generado no contiene geometría.");
            var geometryNodes = fixture.Elements().Where(e => e.DescendantsAndSelf("Solid").Any()).ToList();
            if (geometryNodes.Count == 0) throw new InvalidDataException("El GDML generado no contiene un sólido.");
            XElement group;
            if (geometryNodes.Count == 1 && geometryNodes[0].Name.LocalName == "Group")
            {
                group = geometryNodes[0];
                group.SetAttributeValue("nodeName", options.Name);
            }
            else
            {
                group = new XElement("Group", new XAttribute("nodeName", options.Name));
                foreach (XElement node in geometryNodes) group.Add(node);
            }
            group.Elements("Transformation").Remove();
            Orientation orientation = options.ExplicitOrientation ?? (options.AutoOrient ? b.GetAutomaticOrientation() : Orientation.Identity);
            B transformed = b.Transform(orientation);
            var transformation = new XElement("Transformation");
            double tx,ty,tz;
            if(options.ExplicitOrigin != null){double[] o=orientation.Apply(options.ExplicitOrigin);tx=-o[0];ty=-o[1];tz=-o[2];}
            else{tx=-(transformed.MinX+transformed.MaxX)/2;ty=-(transformed.MinY+transformed.MaxY)/2;tz=-transformed.MinZ;}
            transformation.Add(new XElement("Translation", new XAttribute("trans", V(tx,ty,tz))));
            if (orientation.AngleDegrees > 0.000001) transformation.Add(new XElement("Rotation", new XAttribute("rotAxis", V(orientation.Axis[0], orientation.Axis[1], orientation.Axis[2])), new XAttribute("rotAngle", N(orientation.AngleDegrees))));
            group.Add(transformation);
            group.Remove();
            fixture.ReplaceWith(group); x.Save(path);
        }

        private static B ReadStlBounds(string path)
        {
            byte[] data = File.ReadAllBytes(path); var b = new B();
            if (data.Length >= 84)
            {
                uint count = BitConverter.ToUInt32(data, 80);
                if (84L + count * 50L == data.Length)
                {
                    int offset = 84;
                    for (uint t = 0; t < count; t++, offset += 50)
                    {
                        var p = new double[3][];
                        for (int v = 0; v < 3; v++) p[v] = new[] { (double)BitConverter.ToSingle(data, offset + 12 + v * 12), (double)BitConverter.ToSingle(data, offset + 16 + v * 12), (double)BitConverter.ToSingle(data, offset + 20 + v * 12) };
                        b.AddTriangle(p[0], p[1], p[2]);
                    }
                    if (b.Valid) return b;
                }
            }
            string text = Encoding.ASCII.GetString(data);
            var vertices = Regex.Matches(text, @"(?im)^\s*vertex\s+([-+0-9.eE]+)\s+([-+0-9.eE]+)\s+([-+0-9.eE]+)").Cast<Match>()
                .Select(m => new[] { double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) }).ToList();
            for (int i = 0; i + 2 < vertices.Count; i += 3) b.AddTriangle(vertices[i], vertices[i + 1], vertices[i + 2]);
            if (!b.Valid) throw new InvalidDataException("No se pudieron leer los vértices del STL."); return b;
        }

        private static string SafeName(string value)
        { foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_'); return string.IsNullOrWhiteSpace(value) ? "Garra_3D" : value; }

        private static string PrepareAutomaticPath(Esprit.Document document,
            IWin32Window owner, string requestedName)
        {
            if (string.IsNullOrWhiteSpace(requestedName)) return null;
            string name = SafeName(Path.GetFileNameWithoutExtension(requestedName.Trim()));
            string root = document.Application.Configuration.GetFileDirectory(
                EspritConstants.espFileType.espFileTypeFixtures);
            string folder = Path.Combine(root, "Garras");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, name + ".gdml");
            if (File.Exists(path) && MessageBox.Show(owner,
                Localization.T("Ya existe una garra con ese nombre. ¿Desea reemplazarla?"),
                Localization.T("Crear garras"), MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return null;
            return path;
        }

        private static ExportOptions PromptOptions(IWin32Window owner, string suggestedName)
        {
            using (var form = new Form
            {
                Text = Localization.T("Crear garra"), Font = new Font("Segoe UI", 9F),
                FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(540, 320), MinimizeBox = false, MaximizeBox = false,
                ShowInTaskbar = false, BackColor = Color.FromArgb(246, 248, 249)
            })
            {
                var heading = new Label { Text = Localization.T("Crear una nueva garra"), Font = new Font("Segoe UI", 11F, FontStyle.Bold), AutoSize = true, Location = new Point(24, 18), ForeColor = Color.FromArgb(35, 54, 66) };
                var description = new Label { Text = Localization.T("Indique el nombre con el que se guardará y añadirá al montaje."), AutoSize = true, Location = new Point(24, 48), ForeColor = Color.FromArgb(65, 78, 86) };
                var section = new Label { Text = Localization.T("IDENTIFICACIÓN"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(20, 78), Size = new Size(500, 23), Padding = new Padding(8, 3, 0, 0), BackColor = Color.FromArgb(225, 231, 235), ForeColor = Color.FromArgb(35, 54, 66) };
                var label = new Label { Text = Localization.T("Nombre"), AutoSize = true, Location = new Point(28, 119) };
                var name = new TextBox { Text = Path.GetFileNameWithoutExtension(SafeName(suggestedName)), Location = new Point(105, 115), Width = 354, BorderStyle = BorderStyle.FixedSingle };
                var extension = new Label { Text = ".gdml", AutoSize = true, Location = new Point(466, 119), ForeColor = Color.FromArgb(65, 78, 86) };
                var pathHint = new Label { Text = Localization.T("Ubicación: Fixtures\\Garras"), AutoSize = true, Location = new Point(105, 147), ForeColor = Color.FromArgb(98, 108, 114) };
                var orientation = new Label { Text = Localization.T("REFERENCIA DE MONTAJE"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(20, 181), Size = new Size(500, 23), Padding = new Padding(8, 3, 0, 0), BackColor = Color.FromArgb(225, 231, 235), ForeColor = Color.FromArgb(35, 54, 66) };
                var automatic = new Label { Text = Localization.T("✓  Plano, origen y dirección X definidos"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoSize = true, Location = new Point(28, 222), ForeColor = Color.FromArgb(0, 120, 184) };
                var summary = new Label { Text = Localization.T("Se conservará la referencia validada en la previsualización 3D."), AutoSize = true, Location = new Point(47, 247), ForeColor = Color.FromArgb(65, 78, 86) };
                var ok = new Button { Text = Localization.T("Crear y añadir"), DialogResult = DialogResult.OK, Location = new Point(376, 280), Size = new Size(138, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 120, 184), ForeColor = Color.White };
                ok.FlatAppearance.BorderColor = Color.FromArgb(0, 100, 160);
                var cancel = new Button { Text = Localization.T("Cancelar"), DialogResult = DialogResult.Cancel, Location = new Point(280, 280), Size = new Size(88, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.White };
                cancel.FlatAppearance.BorderColor = Color.FromArgb(165, 171, 176);
                Action validate = () =>
                {
                    string value = name.Text;
                    bool valid = !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.EndsWith(".") && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
                    ok.Enabled = valid;
                    pathHint.Text = valid ? Localization.T("Ubicación: Fixtures\\Garras") : Localization.T("Introduzca un nombre de archivo válido.");
                    pathHint.ForeColor = valid ? Color.FromArgb(98, 108, 114) : Color.FromArgb(190, 55, 45);
                };
                name.TextChanged += (_, __) => validate();
                form.Controls.AddRange(new Control[] { heading, description, section, label, name, extension, pathHint, orientation, automatic, summary, ok, cancel });
                form.AcceptButton = ok; form.CancelButton = cancel;
                form.Shown += (_, __) => { name.SelectAll(); name.Focus(); validate(); };
                if (form.ShowDialog(owner) != DialogResult.OK || string.IsNullOrWhiteSpace(name.Text)) return null;
                return new ExportOptions { Name = Path.GetFileNameWithoutExtension(name.Text.Trim()), AutoOrient = true };
            }
        }

        private static B BoundsOf(Esprit.Solid solid)
        {
            var b = new B(); var body = (EspritSolids.ISolidBody)solid.SolidBody;
            foreach (EspritSolids.ISolidVertex v in body.SolidVertices) { var p = v.Geometry; b.Add(p.X, p.Y, p.Z); }
            if (!b.Valid) throw new InvalidDataException("No se pudieron leer los límites del sólido."); return b;
        }

        private static B BoundsOf(IEnumerable<Esprit.Solid> solids)
        {
            var b = new B();
            foreach (Esprit.Solid solid in solids)
            {
                var body = (EspritSolids.ISolidBody)solid.SolidBody;
                foreach (EspritSolids.ISolidVertex v in body.SolidVertices) { var p = v.Geometry; b.Add(p.X, p.Y, p.Z); }
            }
            if (!b.Valid) throw new InvalidDataException("No se pudieron leer los límites de los sólidos."); return b;
        }

        private static string BuildStl(JawDefinition d)
        {
            double l=d.Length,w=d.Width,h=d.Height,dx=l/d.LevelCount;
            int slices=d.FrontRadius>0?32:1;
            var ys=Enumerable.Range(0,slices+1).Select(i=>-w/2+w*i/slices).ToArray();
            Func<double,double> front=d.FrontRadius>0
                ? new Func<double,double>(y=>-l/2-Math.Sqrt(d.FrontRadius*d.FrontRadius-w*w/4)+Math.Sqrt(Math.Max(0,d.FrontRadius*d.FrontRadius-y*y)))
                : new Func<double,double>(y=>-l/2);
            Func<int,double> levelHeight=i=>d.FrontOnHighStep?h-d.Step*i:h-d.Step*(d.LevelCount-1-i);
            Func<int,double,double> levelStart=(i,y)=>i==0?front(y):-l/2+dx*i;
            Func<int,double> levelEnd=i=>-l/2+dx*(i+1);
            var s=new StringBuilder("solid jaw\n");
            for(int j=0;j<slices;j++)
            {
                double y0=ys[j],y1=ys[j+1];
                Quad(s,new[]{front(y0),y0,0d},new[]{l/2,y0,0d},new[]{l/2,y1,0d},new[]{front(y1),y1,0d});
                for(int i=0;i<d.LevelCount;i++)
                {
                    double z=levelHeight(i),x1=levelEnd(i);
                    Quad(s,new[]{levelStart(i,y0),y0,z},new[]{x1,y0,z},new[]{x1,y1,z},new[]{levelStart(i,y1),y1,z});
                }
                double zf=levelHeight(0);
                Quad(s,new[]{front(y0),y0,0d},new[]{front(y1),y1,0d},new[]{front(y1),y1,zf},new[]{front(y0),y0,zf});
                double zb=levelHeight(d.LevelCount-1);
                Quad(s,new[]{l/2,y0,0d},new[]{l/2,y0,zb},new[]{l/2,y1,zb},new[]{l/2,y1,0d});
                for(int i=0;i<d.LevelCount-1;i++)
                {
                    double x=levelEnd(i),z0=levelHeight(i),z1=levelHeight(i+1);
                    Quad(s,new[]{x,y0,z0},new[]{x,y1,z0},new[]{x,y1,z1},new[]{x,y0,z1});
                }
            }
            foreach(double y in new[]{-w/2,w/2}) for(int i=0;i<d.LevelCount;i++)
            {
                double x0=levelStart(i,y),x1=levelEnd(i),z=levelHeight(i);
                Quad(s,new[]{x0,y,0d},new[]{x1,y,0d},new[]{x1,y,z},new[]{x0,y,z});
            }
            s.Append("endsolid jaw\n");return s.ToString();
        }
        private static void Quad(StringBuilder s,double[]a,double[]b,double[]c,double[]d){Tri(s,a,b,c);Tri(s,a,c,d);}
        private static void Tri(StringBuilder s,double[]a,double[]b,double[]c){double ux=b[0]-a[0],uy=b[1]-a[1],uz=b[2]-a[2],vx=c[0]-a[0],vy=c[1]-a[1],vz=c[2]-a[2],nx=uy*vz-uz*vy,ny=uz*vx-ux*vz,nz=ux*vy-uy*vx,len=Math.Sqrt(nx*nx+ny*ny+nz*nz);if(len>0){nx/=len;ny/=len;nz/=len;}s.AppendFormat(CultureInfo.InvariantCulture,"facet normal {0} {1} {2}\n outer loop\n",nx,ny,nz);foreach(double[]p in new[]{a,b,c})s.AppendFormat(CultureInfo.InvariantCulture,"  vertex {0} {1} {2}\n",p[0],p[1],p[2]);s.Append(" endloop\nendfacet\n");}
        private static void Tri(StringBuilder s,double[,]p,int a,int b,int c){double ux=p[b,0]-p[a,0],uy=p[b,1]-p[a,1],uz=p[b,2]-p[a,2],vx=p[c,0]-p[a,0],vy=p[c,1]-p[a,1],vz=p[c,2]-p[a,2];double nx=uy*vz-uz*vy,ny=uz*vx-ux*vz,nz=ux*vy-uy*vx,len=Math.Sqrt(nx*nx+ny*ny+nz*nz);if(len>0){nx/=len;ny/=len;nz/=len;}s.AppendFormat(CultureInfo.InvariantCulture,"facet normal {0} {1} {2}\n outer loop\n",nx,ny,nz);foreach(int i in new[]{a,b,c})s.AppendFormat(CultureInfo.InvariantCulture,"  vertex {0} {1} {2}\n",p[i,0],p[i,1],p[i,2]);s.Append(" endloop\nendfacet\n");}
        private static string V(double x,double y,double z)=>string.Format(CultureInfo.InvariantCulture,"{0:0.###############} {1:0.###############} {2:0.###############}",x,y,z);
        private static string N(double value)=>value.ToString("0.###############",CultureInfo.InvariantCulture);
        private sealed class Orientation
        {
            public static readonly Orientation Identity = new Orientation(new[,] { { 1d, 0, 0 }, { 0d, 1, 0 }, { 0d, 0, 1 } });
            public Orientation(double[,] matrix) { Matrix = matrix; ToAxisAngle(matrix, out double[] axis, out double angle); Axis = axis; AngleDegrees = angle; }
            public double[,] Matrix { get; }
            public double[] Axis { get; }
            public double AngleDegrees { get; }
            public double[] Apply(double[] p) => new[] { Matrix[0,0]*p[0]+Matrix[0,1]*p[1]+Matrix[0,2]*p[2], Matrix[1,0]*p[0]+Matrix[1,1]*p[1]+Matrix[1,2]*p[2], Matrix[2,0]*p[0]+Matrix[2,1]*p[1]+Matrix[2,2]*p[2] };
            public static Orientation FromFlat(double[] m) => new Orientation(new[,]{{m[0],m[1],m[2]},{m[3],m[4],m[5]},{m[6],m[7],m[8]}});
            private static void ToAxisAngle(double[,] m, out double[] axis, out double degrees)
            {
                double cos = Math.Max(-1, Math.Min(1, (m[0,0]+m[1,1]+m[2,2]-1)/2));
                double angle = Math.Acos(cos); degrees = angle * 180 / Math.PI;
                if (angle < 1e-8) { axis = new[] { 0d, 0, 1 }; degrees = 0; return; }
                if (Math.PI-angle < 1e-6) { double x=Math.Sqrt(Math.Max(0,(m[0,0]+1)/2)),y=Math.Sqrt(Math.Max(0,(m[1,1]+1)/2)),z=Math.Sqrt(Math.Max(0,(m[2,2]+1)/2)); if(m[0,1]<0)y=-y;if(m[0,2]<0)z=-z;axis=Normalize(new[]{x,y,z});return; }
                double s = 2 * Math.Sin(angle); axis = Normalize(new[] { (m[2,1]-m[1,2])/s, (m[0,2]-m[2,0])/s, (m[1,0]-m[0,1])/s });
            }
        }

        private sealed class B
        {
            private readonly List<double[]> points = new List<double[]>();
            private readonly List<Triangle> triangles = new List<Triangle>();
            public double MinX=double.PositiveInfinity,MinY=double.PositiveInfinity,MinZ=double.PositiveInfinity,MaxX=double.NegativeInfinity,MaxY=double.NegativeInfinity,MaxZ=double.NegativeInfinity;
            public bool Valid => !double.IsInfinity(MinX);
            public void Add(double x,double y,double z){points.Add(new[]{x,y,z});MinX=Math.Min(MinX,x);MinY=Math.Min(MinY,y);MinZ=Math.Min(MinZ,z);MaxX=Math.Max(MaxX,x);MaxY=Math.Max(MaxY,y);MaxZ=Math.Max(MaxZ,z);}
            public void AddTriangle(double[] a,double[] b,double[] c){Add(a[0],a[1],a[2]);Add(b[0],b[1],b[2]);Add(c[0],c[1],c[2]);double[] cross=Cross(new[]{b[0]-a[0],b[1]-a[1],b[2]-a[2]},new[]{c[0]-a[0],c[1]-a[1],c[2]-a[2]});double area=Math.Sqrt(Dot(cross,cross))/2;if(area>1e-12)triangles.Add(new Triangle{Normal=Normalize(cross),Area=area,Center=new[]{(a[0]+b[0]+c[0])/3,(a[1]+b[1]+c[1])/3,(a[2]+b[2]+c[2])/3}});}
            public B Transform(Orientation o){var r=new B();foreach(var p in points){double[] q=o.Apply(p);r.Add(q[0],q[1],q[2]);}return r;}
            public Orientation GetAutomaticOrientation()
            {
                if (points.Count < 3) return Orientation.Identity;
                double[] c={points.Average(p=>p[0]),points.Average(p=>p[1]),points.Average(p=>p[2])};
                var a=new double[3,3]; foreach(var p in points) for(int i=0;i<3;i++) for(int j=0;j<3;j++) a[i,j]+=(p[i]-c[i])*(p[j]-c[j]);
                var v=new[,]{{1d,0,0},{0d,1,0},{0d,0,1}}; Jacobi(a,v);
                var axes=Enumerable.Range(0,3).Select(i=>new { Value=a[i,i], Axis=Normalize(new[]{v[0,i],v[1,i],v[2,i]}) }).OrderByDescending(x=>x.Value).ToList();
                double[] z=FindBaseAxis(axes.Select(e=>e.Axis).ToList());
                double[] x=axes.Select(e=>new { e.Value, Axis=Normalize(new[]{e.Axis[0]-Dot(e.Axis,z)*z[0],e.Axis[1]-Dot(e.Axis,z)*z[1],e.Axis[2]-Dot(e.Axis,z)*z[2]}) }).Where(e=>Math.Abs(Dot(e.Axis,z))<.999).OrderByDescending(e=>e.Value).First().Axis;
                double[] y=Normalize(Cross(z,x)); x=Normalize(Cross(y,z));
                double min=points.Min(p=>Dot(p,z)),max=points.Max(p=>Dot(p,z)),tol=Math.Max(1e-6,(max-min)*0.02);
                int atMin=points.Count(p=>Dot(p,z)<=min+tol),atMax=points.Count(p=>Dot(p,z)>=max-tol); if(atMax>atMin){z=Neg(z);y=Neg(y);}
                double xmin=points.Min(p=>Dot(p,x)),xmax=points.Max(p=>Dot(p,x)),xtol=Math.Max(1e-6,(xmax-xmin)*0.15);
                double low=points.Where(p=>Dot(p,x)<=xmin+xtol).Average(p=>Dot(p,z)); double high=points.Where(p=>Dot(p,x)>=xmax-xtol).Average(p=>Dot(p,z)); if(high<low){x=Neg(x);y=Neg(y);}
                return new Orientation(new[,]{{x[0],x[1],x[2]},{y[0],y[1],y[2]},{z[0],z[1],z[2]}});
            }
            private double[] FindBaseAxis(List<double[]> fallback)
            {
                if(triangles.Count==0)return Normalize(Cross(fallback[0],fallback[1]));
                var candidates=new List<double[]>();foreach(var t in triangles.OrderByDescending(t=>t.Area)){double[] n=t.Normal;if(candidates.All(c=>Math.Abs(Dot(c,n))<.985))candidates.Add(n);if(candidates.Count>=12)break;}
                double bestScore=double.NegativeInfinity;double[] best=null;bool flip=false;
                foreach(var n in candidates){double min=points.Min(p=>Dot(p,n)),max=points.Max(p=>Dot(p,n)),tol=Math.Max(1e-5,(max-min)*.01);double amin=triangles.Where(t=>Math.Abs(Dot(t.Normal,n))>.985&&Dot(t.Center,n)<=min+tol).Sum(t=>t.Area),amax=triangles.Where(t=>Math.Abs(Dot(t.Normal,n))>.985&&Dot(t.Center,n)>=max-tol).Sum(t=>t.Area);double score=Math.Max(amin,amax)*(1+Math.Abs(amin-amax)/(amin+amax+1e-9));if(score>bestScore){bestScore=score;best=n;flip=amax>amin;}}
                return flip?Neg(best):best;
            }
            private sealed class Triangle{public double[] Normal;public double[] Center;public double Area;}
            private static void Jacobi(double[,] a,double[,] v){for(int n=0;n<40;n++){int p=0,q=1;double max=Math.Abs(a[0,1]);if(Math.Abs(a[0,2])>max){p=0;q=2;max=Math.Abs(a[0,2]);}if(Math.Abs(a[1,2])>max){p=1;q=2;max=Math.Abs(a[1,2]);}if(max<1e-10)return;double phi=.5*Math.Atan2(2*a[p,q],a[q,q]-a[p,p]),cs=Math.Cos(phi),sn=Math.Sin(phi);for(int i=0;i<3;i++){double aip=a[i,p],aiq=a[i,q];a[i,p]=cs*aip-sn*aiq;a[i,q]=sn*aip+cs*aiq;}for(int i=0;i<3;i++){double api=a[p,i],aqi=a[q,i];a[p,i]=cs*api-sn*aqi;a[q,i]=sn*api+cs*aqi;double vip=v[i,p],viq=v[i,q];v[i,p]=cs*vip-sn*viq;v[i,q]=sn*vip+cs*viq;}}}
        }
        private static double Dot(double[] a,double[] b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
        private static double[] Cross(double[] a,double[] b)=>new[]{a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]};
        private static double[] Normalize(double[] a){double l=Math.Sqrt(Dot(a,a));return l<1e-12?new[]{0d,0,1}:new[]{a[0]/l,a[1]/l,a[2]/l};}
        private static double[] Neg(double[] a)=>new[]{-a[0],-a[1],-a[2]};
    }
}
