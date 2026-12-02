using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace EspritSolidFixture
{
    internal static class Localization
    {
        private static bool _english = string.Equals(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "en",
            StringComparison.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> English =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Preparación de utillaje"] = "Fixture Preparation",
                ["Utillaje CAD"] = "CAD Fixture",
                ["Prepara la pieza, el bruto y el árbol de utillajes, y crea el montaje completo en ESPRIT."] =
                    "Prepares the part, stock, and fixture tree, and creates the complete mounting assembly in ESPRIT.",
                ["Prepare el conjunto para el montaje"] = "Prepare the assembly for mounting",
                ["Seleccione la pieza y el bruto, y añada los elementos que necesite al montaje."] =
                    "Select the part and stock, then add the required mounting elements.",
                ["Pieza"] = "Part",
                ["Pieza existente"] = "Existing part",
                ["Sólido de pieza"] = "Part solid",
                ["Tipo de bruto"] = "Stock type",
                ["Bloque"] = "Block",
                ["Barra"] = "Bar",
                ["Sólido"] = "Solid",
                ["Desde archivo"] = "From file",
                ["Sólido de bruto"] = "Stock solid",
                ["Ajuste automático"] = "Automatic fit",
                ["Aplicar definición"] = "Apply definition",
                ["Longitud X"] = "Length X",
                ["Longitud Y"] = "Length Y",
                ["Longitud Z"] = "Length Z",
                ["Altura Z"] = "Height Z",
                ["Diámetro exterior"] = "Outside diameter",
                ["Diámetro interior"] = "Inside diameter",
                ["Centrada"] = "Centered",
                ["Alinear a la izquierda"] = "Align left",
                ["Alinear a la derecha"] = "Align right",
                ["Izquierda Derecha Márgenes"] = "Left/right margins",
                ["Margen izq."] = "Left margin",
                ["Margen der."] = "Right margin",
                ["Árbol de montaje"] = "Mounting tree",
                ["Accesorio"] = "Fixture",
                ["Garras"] = "Jaws",
                ["Utillaje"] = "CAD fixture",
                ["Subir elemento"] = "Move item up",
                ["Bajar elemento"] = "Move item down",
                ["Eliminar elemento"] = "Remove item",
                ["Sólidos de utillaje"] = "CAD fixture solids",
                ["Combinar sólidos"] = "Combine solids",
                ["✓  Combinar sólidos"] = "✓  Combine solids",
                ["✓  Terminar selección"] = "✓  Finish selection",
                ["Terminar selección de utillajes"] = "Finish fixture selection",
                ["Recuadro: selección por ventana   •   Flecha: selección de sólido"] =
                    "Box: window selection   •   Arrow: solid selection",
                ["Cero pieza y amarre"] = "Work offset and clamping",
                ["Automático"] = "Automatic",
                ["Seleccionar en la pieza"] = "Select on part",
                ["Seleccione un punto, vértice o centro"] = "Select a point, vertex, or center",
                ["Profundidad de amarre"] = "Clamping depth",
                ["Crear plano con el nombre del cero"] = "Create a work plane named after the offset",
                ["Pareja de montaje"] = "Mounting pair",
                ["Interior 1–2"] = "Inner 1–2",
                ["Exterior 3–4"] = "Outer 3–4",
                ["Pareja 1–2"] = "Pair 1–2",
                ["Intermedia 3–4"] = "Middle 3–4",
                ["Exterior 5–6"] = "Outer 5–6",
                ["Orientación"] = "Orientation",
                ["Normal"] = "Normal",
                ["Giro Z 180°"] = "Rotate Z 180°",
                ["Dirección de apriete"] = "Clamping direction",
                ["Hacia dentro"] = "Inward",
                ["Hacia fuera"] = "Outward",
                ["Esquema superior · Solo previsualización"] =
                    "Top-view diagram · Preview only",
                ["Vista superior de las garras"] = "Jaw top view",
                ["Previsualización superior de las garras"] = "Jaw top-view preview",
                ["Editar"] = "Edit",
                ["Eliminar"] = "Remove",
                ["Cero automático"] = "Automatic offset",
                ["Cero automático  •  Plano con nombre del cero  •  Amarre 3,00 mm"] =
                    "Automatic offset  •  Work plane named after offset  •  Clamping 3.00 mm",
                ["Plano con nombre del cero"] = "Work plane named after offset",
                ["Sin plano de trabajo"] = "No work plane",
                ["Cara de montaje"] = "Mounting face",
                ["Cara inferior\r\nZ normal"] = "Bottom face\r\nNormal Z",
                ["Cara superior\r\nGiro Y 180° + Z 180°"] = "Top face\r\nRotate Y 180° + Z 180°",
                ["Destino del montaje"] = "Mounting destination",
                ["Configuración principal\r\nMontar en la primera fase"] =
                    "Main setup\r\nMount in the first phase",
                ["Nueva configuración\r\nCrear la siguiente fase"] =
                    "New setup\r\nCreate the next phase",
                ["Nuevo archivo ESPRIT\r\nCrear la siguiente fase en otro archivo"] =
                    "New ESPRIT file\r\nCreate the next phase in another file",
                ["Nuevo archivo ESPRIT\r\nCrear la siguiente fase"] =
                    "New ESPRIT file\r\nCreate the next phase",
                ["Máquina"] = "Machine",
                ["Abra o cree primero un documento ESPRIT."] =
                    "Open or create an ESPRIT document first.",
                ["El documento no contiene ningún sólido.\r\n\r\n¿Desea importar ahora el archivo de la pieza?"] =
                    "The document does not contain any solids.\r\n\r\nWould you like to import the part file now?",
                ["Seleccionar archivo de pieza"] = "Select part file",
                ["Importar archivo de pieza"] = "Import part file",
                ["Archivos CAD compatibles|*.x_t;*.x_b;*.step;*.stp;*.iges;*.igs;*.sat;*.sldprt;*.prt;*.jt;*.stl|Todos los archivos (*.*)|*.*"] =
                    "Compatible CAD files|*.x_t;*.x_b;*.step;*.stp;*.iges;*.igs;*.sat;*.sldprt;*.prt;*.jt;*.stl|All files (*.*)|*.*",
                ["No se pudo importar el archivo de pieza:\r\n"] =
                    "Unable to import the part file:\r\n",
                ["El archivo seleccionado no contiene ningún sólido válido."] =
                    "The selected file does not contain a valid solid.",
                ["El archivo contiene varios sólidos. Seleccione el sólido de pieza."] =
                    "The file contains multiple solids. Select the part solid.",
                ["No se pudo abrir la preparación de utillaje:\r\n"] =
                    "Unable to open Fixture Preparation:\r\n",
                ["Seleccione una máquina en el árbol de montaje."] =
                    "Select a machine in the mounting tree.",
                ["Nombre ESPRIT"] = "ESPRIT name",
                ["Seleccione una máquina .mprj"] = "Select an .mprj machine",
                ["Aceptar"] = "OK",
                ["Cancelar"] = "Cancel",
                ["Estado de la preparación"] = "Preparation status",
                ["Listo para crear el montaje."] = "Ready to create the mounting assembly.",
                ["Defina o seleccione el bruto."] = "Define or select the stock.",
                ["Ningún archivo STL seleccionado"] = "No STL file selected",
                ["Selección individual: elige un sólido completo en la vista"] =
                    "Individual selection: select a complete solid in the view",
                ["Selección de sólidos activa. Haz clic sobre un sólido."] =
                    "Solid selection is active. Click a solid.",
                ["Selección por ventana activa. Arrastra una ventana en la vista."] =
                    "Window selection is active. Drag a window in the view.",
                ["Selección finalizada. Haz clic en un recuadro para reactivarla."] =
                    "Selection finished. Click a selection box to reactivate it.",
                ["La selección no contenía sólidos completos."] =
                    "The selection did not contain complete solids.",
                ["Selecciona uno o varios sólidos"] = "Select one or more solids",
                ["1 sólido añadido."] = "1 solid added.",
                ["1 sólido retirado de la selección."] = "1 solid removed from the selection.",
                ["Seleccionar accesorio de ESPRIT"] = "Select ESPRIT accessory",
                ["Seleccionar garras de ESPRIT"] = "Select ESPRIT jaws",
                ["Seleccionar utillajes CAD"] = "Select CAD fixtures",
                ["Seleccionar archivo STL para el bruto"] = "Select an STL stock file",
                ["Seleccionar archivo STL"] = "Select STL file",
                ["Seleccionar un archivo STL"] = "Select an STL file",
                ["Seleccionar máquina para el nuevo archivo ESPRIT"] =
                    "Select the machine for the new ESPRIT file",
                ["Seleccionar máquina para el nuevo archivo"] = "Select machine for new file",
                ["Seleccionar máquina de ESPRIT"] = "Select ESPRIT machine",
                ["Seleccionar el cero de pieza en la vista"] = "Select work offset in the view",
                ["Seleccionar el cero en la vista de pieza"] = "Select the offset in the part view",
                ["Seleccionar sólido completo"] = "Select complete solid",
                ["Seleccione el sólido de pieza."] = "Select the part solid.",
                ["Seleccione primero el sólido de pieza."] = "Select the part solid first.",
                ["Seleccione el punto que se usará como cero de pieza."] =
                    "Select the point to use as the work offset.",
                ["Seleccione el cero de pieza: punto, vértice o centro"] =
                    "Select the work offset: point, vertex, or center",
                ["Indique una profundidad de amarre válida."] = "Enter a valid clamping depth.",
                ["Revise las medidas y los márgenes del bruto."] =
                    "Check the stock dimensions and margins.",
                ["Termine la selección de utillajes para continuar."] =
                    "Finish selecting fixtures to continue.",
                ["Aplique la definición del cero y del amarre para continuar."] =
                    "Apply the work offset and clamping definition to continue.",
                ["Seleccione la máquina del nuevo archivo ESPRIT."] =
                    "Select the machine for the new ESPRIT file.",
                ["Seleccione la pieza que se utilizará en el nuevo archivo."] =
                    "Select the part to use in the new file.",
                ["Indique un nombre y una carpeta válidos para el nuevo archivo."] =
                    "Enter a valid name and folder for the new file.",
                ["Seleccione la máquina que se cargará en el nuevo archivo ESPRIT."] =
                    "Select the machine to load in the new ESPRIT file.",
                ["Se reutilizará la pieza actual y el material restante de la última operación."] =
                    "The current part and remaining stock from the last operation will be reused.",
                ["Se reutilizarán la pieza y el bruto de la fase anterior."] =
                    "The part and stock from the previous phase will be reused.",
                ["Bruto definido. Pulse de nuevo Bloque o Barra para editarlo."] =
                    "Stock defined. Click Block or Bar again to edit it.",
                ["Crea un único GDML con todos los sólidos seleccionados."] =
                    "Creates one GDML from all selected solids.",
                ["Añada primero la mordaza o el accesorio sobre el que se montarán las garras."] =
                    "Add the vise or accessory on which the jaws will be mounted first.",
                ["No se encontraron puntos de montaje."] = "No mounting points were found.",
                ["Guardar nueva fase de ESPRIT"] = "Save new ESPRIT phase",
                ["Cambiar carpeta del nuevo archivo ESPRIT"] =
                    "Change the folder for the new ESPRIT file",
                ["Archivos ESPRIT (*.esprit)|*.esprit"] = "ESPRIT files (*.esprit)|*.esprit",
                ["Archivos STL (*.stl)|*.stl|Todos los archivos (*.*)|*.*"] =
                    "STL files (*.stl)|*.stl|All files (*.*)|*.*",
                ["Máquinas ESPRIT (*.mprj)|*.mprj|Todos los archivos (*.*)|*.*"] =
                    "ESPRIT machines (*.mprj)|*.mprj|All files (*.*)|*.*",
                ["Accesorios ESPRIT (*.gdml)|*.gdml|Todos los archivos (*.*)|*.*"] =
                    "ESPRIT accessories (*.gdml)|*.gdml|All files (*.*)|*.*",
                ["ESPRIT no reconoció el archivo seleccionado como una máquina válida."] =
                    "ESPRIT did not recognize the selected file as a valid machine.",
                ["Utillaje CAD combinado"] = "Combined CAD fixture",
                ["montar el utillaje y la pieza en la máquina"] =
                    "mount the fixture and part on the machine",
                ["crear los archivos GDML de utillaje"] = "create the fixture GDML files",
                ["actualizar la pieza y el bruto"] = "update the part and stock",
                ["No se pudieron calcular los límites del sólido "] =
                    "The solid bounds could not be calculated for ",
                ["No se encontró el archivo de bruto seleccionado."] =
                    "The selected stock file was not found.",
                ["La pieza de trabajo no contiene un bruto para calcular su referencia."] =
                    "The workpiece does not contain stock from which to calculate its reference.",
                ["No se pudo obtener el límite inferior del tipo de bruto configurado."] =
                    "Unable to obtain the lower bound of the configured stock type.",
                ["El límite inferior del bruto no es válido."] =
                    "The stock lower bound is not valid.",
                ["No se encontró la máquina seleccionada."] =
                    "The selected machine was not found.",
                ["No se pudo recuperar la pieza de trabajo configurada."] =
                    "The configured workpiece could not be retrieved.",
                ["Las garras necesitan una mordaza o accesorio padre."] =
                    "The jaws require a parent vise or accessory.",
                ["El accesorio seleccionado no admite garras en este punto del montaje."] =
                    "The selected accessory does not accept jaws at this mounting point.",
                ["Seleccione al menos un punto de montaje para las garras."] =
                    "Select at least one jaw mounting point.",
                ["ESPRIT no encontró puntos de montaje compatibles para las garras."] =
                    "ESPRIT did not find compatible jaw mounting points.",
                ["El accesorio no dispone de todos los puntos de montaje seleccionados."] =
                    "The accessory does not contain all selected mounting points.",
                ["aplicar la dirección inversa de apriete"] =
                    "apply the reversed clamping direction",
                ["No se encontró el archivo GDML de las garras."] =
                    "The jaw GDML file was not found.",
                ["No se pudo medir la altura de las garras desde su plano de montaje: "] =
                    "The jaw height could not be measured from its mounting plane: ",
                ["El GDML no contiene una malla de sólidos válida."] =
                    "The GDML does not contain a valid solid mesh.",
                ["Error al "] = "Error while attempting to ",
                ["No se pudo "] = "Unable to ",
                ["Ya existe el archivo "] = "The file already exists: ",
                [". Indique otro nombre."] = ". Enter a different name."
            };

        internal static bool IsEnglish => _english;

        internal static void Initialize(int lcid)
        {
            try
            {
                _english = string.Equals(CultureInfo.GetCultureInfo(lcid)
                    .TwoLetterISOLanguageName, "en", StringComparison.OrdinalIgnoreCase);
            }
            catch { }
        }

        internal static string T(string spanish)
        {
            if (!_english || string.IsNullOrEmpty(spanish)) return spanish;
            if (English.TryGetValue(spanish, out string translated)) return translated;

            string value = spanish;
            foreach (KeyValuePair<string, string> item in English
                .Where(item => item.Key.Length >= 18)
                .OrderByDescending(item => item.Key.Length))
                value = value.Replace(item.Key, item.Value);

            value = Regex.Replace(value, @"^(\d+) sólidos seleccionados$", "$1 solids selected");
            value = Regex.Replace(value, @"^1 sólido seleccionado$", "1 solid selected");
            value = Regex.Replace(value, @"^0 sólidos seleccionados$", "0 solids selected");
            value = Regex.Replace(value, @"^(\d+) sólidos añadidos\.$", "$1 solids added.");
            value = Regex.Replace(value, @"^(\d+) sólidos retirados de la selección\.$",
                "$1 solids removed from the selection.");
            value = Regex.Replace(value,
                @"^(\d+) añadido\(s\) y (\d+) retirado\(s\)\.$",
                "$1 added and $2 removed.");
            value = value.Replace(" — Sólido ", " — Solid ")
                .Replace("  •  Par interior 1–2", "  •  Inner pair 1–2")
                .Replace("  •  Par exterior 3–4", "  •  Outer pair 3–4")
                .Replace("  •  Pareja ", "  •  Pair ")
                .Replace("  •  Invertidas", "  •  Reversed")
                .Replace("  •  Giro Z 180°", "  •  Rotate Z 180°")
                .Replace("  •  Apriete hacia fuera", "  •  Outward clamping")
                .Replace("Amarre ", "Clamping ")
                .Replace("Cero automático", "Automatic offset")
                .Replace("No se pudo ", "Unable to ")
                .Replace("Error al ", "Error while attempting to ");
            return value;
        }

        internal static void Apply(Control root)
        {
            if (!_english || root == null) return;
            TranslateControl(root);
        }

        private static void TranslateControl(Control control)
        {
            control.Text = T(control.Text);
            control.TextChanged += TranslateTextChanged;
            if (control is ComboBox combo)
            {
                for (int index = 0; index < combo.Items.Count; index++)
                    if (combo.Items[index] is string item)
                        combo.Items[index] = T(item);
            }
            if (control is TreeView tree)
                TranslateNodes(tree.Nodes);
            control.ControlAdded += (sender, args) => TranslateControl(args.Control);
            foreach (Control child in control.Controls) TranslateControl(child);
        }

        private static void TranslateTextChanged(object sender, EventArgs args)
        {
            var control = sender as Control;
            if (control == null) return;
            string translated = T(control.Text);
            if (!string.Equals(translated, control.Text, StringComparison.Ordinal))
                control.Text = translated;
        }

        private static void TranslateNodes(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                node.Text = T(node.Text);
                TranslateNodes(node.Nodes);
            }
        }
    }
}
