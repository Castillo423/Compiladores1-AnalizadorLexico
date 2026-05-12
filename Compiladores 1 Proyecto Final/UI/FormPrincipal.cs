using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AnalizadorLexico.Core;
using Motor = AnalizadorLexico.Core.AnalizadorLexico;

namespace AnalizadorLexico.UI
{
    public class FormPrincipal : Form
    {
        private static readonly Color C_Fondo = Color.FromArgb(18, 18, 24);
        private static readonly Color C_Panel = Color.FromArgb(26, 26, 36);
        private static readonly Color C_Tarjeta = Color.FromArgb(34, 34, 48);
        private static readonly Color C_Borde = Color.FromArgb(55, 55, 75);
        private static readonly Color C_Acento = Color.FromArgb(99, 179, 237);
        private static readonly Color C_Verde = Color.FromArgb(104, 211, 145);
        private static readonly Color C_Rojo = Color.FromArgb(252, 129, 129);
        private static readonly Color C_Naranja = Color.FromArgb(251, 191, 36);
        private static readonly Color C_Texto = Color.FromArgb(226, 232, 240);
        private static readonly Color C_TextoSub = Color.FromArgb(113, 128, 150);
        private static readonly Color C_InputFondo = Color.FromArgb(15, 15, 22);


        private static readonly Font F_Titulo = new Font("Segoe UI", 13f, FontStyle.Bold);
        private static readonly Font F_Label = new Font("Segoe UI", 8f, FontStyle.Bold);
        private static readonly Font F_Mono = new Font("Consolas", 10f);
        private static readonly Font F_Boton = new Font("Segoe UI", 10f, FontStyle.Bold);
        private static readonly Font F_Status = new Font("Segoe UI", 8.5f);
        private static readonly Font F_NodeAFN = new Font("Consolas", 8f, FontStyle.Bold);

        private RichTextBox _txtRegex;
        private RichTextBox _txtCodigo;
        private Button _btnConstruir;
        private Button _btnAnalizar;
        private Button _btnLimpiar;

        private Button[] _tabBtns;
        private Panel[] _tabPanels;


        private DataGridView _gridTokens;
        private DataGridView _gridTabla;
        private DataGridView _gridErrores;
        private Panel _panelAFN;

        private Label _lblStatus;

        private AFN _afnActual;
        private readonly List<(string Nombre, AFN Automata)> _afnsDefinidos
            = new List<(string, AFN)>();

        private List<Estado> _nodosAFN = new List<Estado>();
        private Dictionary<int, PointF> _posNodos = new Dictionary<int, PointF>();
        private const int R = 26;

        public FormPrincipal()
        {
            SuspendLayout();
            BuildUI();
            ResumeLayout(false);
            PerformLayout();
        }

        private void BuildUI()
        {
            Text = "⚙  Analizador Léxico — Compiladores I";
            Size = new Size(1350, 840);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = C_Fondo;
            ForeColor = C_Texto;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                BackColor = C_Fondo,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 430));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            Controls.Add(root);

            var hdr = BuildHeader();
            root.Controls.Add(hdr, 0, 0);
            root.SetColumnSpan(hdr, 2);

            root.Controls.Add(BuildPanelEntradas(), 0, 1);
            root.Controls.Add(BuildPanelResultados(), 1, 1);

            var sb = BuildStatusBar();
            root.Controls.Add(sb, 0, 2);
            root.SetColumnSpan(sb, 2);
        }

        private Panel BuildHeader()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = C_Panel, Padding = new Padding(16, 0, 16, 0) };
            p.Controls.Add(new Label
            {
                Text = "⚙  ANALIZADOR LÉXICO  ·  Algoritmo de Thompson",
                Font = F_Titulo,
                ForeColor = C_Acento,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false
            });
            p.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 2, BackColor = C_Acento });
            return p;
        }

        private Panel BuildPanelEntradas()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = C_Panel, Padding = new Padding(14, 14, 8, 14) };

            var lay = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                BackColor = Color.Transparent
            };
            lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            lay.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
            p.Controls.Add(lay);

            lay.Controls.Add(MkLabel("EXPRESIÓN REGULAR", C_Acento), 0, 0);

            _txtRegex = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = C_InputFondo,
                ForeColor = C_Naranja,
                Font = F_Mono,
                BorderStyle = BorderStyle.None,
                Text = "(a|b)*abb"
            };
            lay.Controls.Add(BorderWrap(_txtRegex), 0, 1);

            _btnConstruir = MkBtn("▶  CONSTRUIR AFN", C_Acento);
            _btnConstruir.Click += BtnConstruir_Click;
            lay.Controls.Add(_btnConstruir, 0, 2);

            lay.Controls.Add(MkLabel("CADENA / CÓDIGO FUENTE", C_Verde), 0, 3);

            _txtCodigo = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = C_InputFondo,
                ForeColor = C_Texto,
                Font = F_Mono,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Both,
                AcceptsTab = true,
                Text = "int valor = 123;\r\nif (valor >= 10) {\r\n    return valor * 2;\r\n}\r\n// Número mal formado:\r\nfloat x = 3.14abc;\r\n@error_char"
            };
            lay.Controls.Add(BorderWrap(_txtCodigo), 0, 4);

            var btnPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 6, 0, 0)
            };
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));

            _btnAnalizar = MkBtn("⚡  ANALIZAR", C_Verde);
            _btnAnalizar.Click += BtnAnalizar_Click;
            btnPanel.Controls.Add(_btnAnalizar, 0, 0);

            _btnLimpiar = MkBtn("✕  LIMPIAR", C_Borde);
            _btnLimpiar.ForeColor = C_TextoSub;
            _btnLimpiar.Click += BtnLimpiar_Click;
            btnPanel.Controls.Add(_btnLimpiar, 1, 0);

            lay.Controls.Add(btnPanel, 0, 5);
            return p;
        }

        private Panel BuildPanelResultados()
        {
            var outer = new Panel { Dock = DockStyle.Fill, BackColor = C_Fondo, Padding = new Padding(8, 14, 14, 14) };

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            outer.Controls.Add(root);

            var tabBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = C_Panel
            };
            for (int i = 0; i < 4; i++)
                tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            string[] names = { "  TOKENS", "  TABLA DE SÍMBOLOS", "  ERRORES", "  AFN (Thompson)" };
            _tabBtns = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Dock = DockStyle.Fill,
                    Text = names[i],
                    Font = F_Label,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    BackColor = C_Panel,
                    ForeColor = C_TextoSub,
                    Margin = new Padding(0)
                };
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = C_Tarjeta;
                b.Click += (s, e) => ActivarTab(idx);
                _tabBtns[i] = b;
                tabBar.Controls.Add(b, i, 0);
            }
            root.Controls.Add(tabBar, 0, 0);

            var contenedor = new Panel { Dock = DockStyle.Fill, BackColor = C_Tarjeta };
            root.Controls.Add(contenedor, 0, 1);

            _tabPanels = new Panel[4];

            _gridTokens = MkGrid(new[] { ("Lexema", 160), ("Tipo", 130), ("Valor", 130), ("Fila", 55), ("Columna", 65) });
            _tabPanels[0] = WrapInPanel(_gridTokens);

            _gridTabla = MkGrid(new[] { ("Lexema", 160), ("Tipo", 130), ("Valor", 130), ("Fila", 55), ("Columna", 65) });
            _tabPanels[1] = WrapInPanel(_gridTabla);

            _gridErrores = MkGrid(new[] { ("Carácter", 80), ("Mensaje", 300), ("Fila", 55), ("Columna", 65) });
            _tabPanels[2] = WrapInPanel(_gridErrores);

            _panelAFN = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = C_InputFondo,
                AutoScroll = true
            };
            _panelAFN.Paint += PanelAFN_Paint;
            _tabPanels[3] = new Panel { Dock = DockStyle.Fill, BackColor = C_InputFondo };
            _tabPanels[3].Controls.Add(_panelAFN);

            foreach (var panel in _tabPanels)
            {
                panel.Visible = false;
                contenedor.Controls.Add(panel);
            }

            ActivarTab(0);
            return outer;
        }

        private Panel BuildStatusBar()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(12, 12, 18), Padding = new Padding(16, 0, 16, 0) };
            _lblStatus = new Label
            {
                Dock = DockStyle.Fill,
                Font = F_Status,
                ForeColor = C_TextoSub,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Listo. Ingresa una expresión regular y una cadena para comenzar."
            };
            p.Controls.Add(_lblStatus);
            return p;
        }


        private void ActivarTab(int idx)
        {
            for (int i = 0; i < _tabPanels.Length; i++)
            {
                _tabPanels[i].Visible = (i == idx);
                _tabBtns[i].BackColor = (i == idx) ? C_Tarjeta : C_Panel;
                _tabBtns[i].ForeColor = (i == idx) ? C_Acento : C_TextoSub;
            }
        }


        private void CalcularPosicionesAFN()
        {
            _posNodos.Clear();
            if (_afnActual == null) return;

            _nodosAFN = _afnActual.ObtenerTodosLosEstados();

            var capas = new List<List<Estado>>();
            var visitados = new Dictionary<int, int>(); 
            var cola = new Queue<Estado>();

            cola.Enqueue(_afnActual.Inicio);
            visitados[_afnActual.Inicio.Id] = 0;

            while (cola.Count > 0)
            {
                var est = cola.Dequeue();
                int capa = visitados[est.Id];
                while (capas.Count <= capa) capas.Add(new List<Estado>());
                capas[capa].Add(est);

                foreach (var t in est.Transiciones)
                {
                    if (!visitados.ContainsKey(t.Destino.Id))
                    {
                        visitados[t.Destino.Id] = capa + 1;
                        cola.Enqueue(t.Destino);
                    }
                }
            }

            foreach (var n in _nodosAFN)
            {
                if (!visitados.ContainsKey(n.Id))
                {
                    if (capas.Count == 0) capas.Add(new List<Estado>());
                    capas[capas.Count - 1].Add(n);
                }
            }

            int colSep = 110;
            int rowSep = 72;
            int offsetX = 65;
            int offsetY = 60;

            int maxPorCapa = 1;
            foreach (var c in capas) if (c.Count > maxPorCapa) maxPorCapa = c.Count;
            int alturaTotal = maxPorCapa * rowSep;

            for (int c = 0; c < capas.Count; c++)
            {
                var capa = capas[c];
                int total = capa.Count;
                for (int r = 0; r < total; r++)
                {
                    float x = offsetX + c * colSep;
                    float y = offsetY + (alturaTotal / 2f) + (r - (total - 1) / 2f) * rowSep;
                    _posNodos[capa[r].Id] = new PointF(x, y);
                }
            }

            float maxX = 200, maxY = 200;
            foreach (var pt in _posNodos.Values)
            {
                if (pt.X > maxX) maxX = pt.X;
                if (pt.Y > maxY) maxY = pt.Y;
            }
            _panelAFN.Width = Math.Max(_panelAFN.Parent != null ? _panelAFN.Parent.Width : 600, (int)maxX + 100);
            _panelAFN.Height = Math.Max(_panelAFN.Parent != null ? _panelAFN.Parent.Height : 400, (int)maxY + 80);
        }

        private void PanelAFN_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(C_InputFondo);

            if (_afnActual == null || _posNodos.Count == 0)
            {
                using (var br = new SolidBrush(C_TextoSub))
                    g.DrawString("[ Ingresa una expresión regular y pulsa 'Construir AFN' ]",
                        F_Mono, br, 20f, 20f);
                return;
            }

            using (var penN = new Pen(C_Borde, 1.6f) { CustomEndCap = new AdjustableArrowCap(5, 5) })
            using (var penE = new Pen(Color.FromArgb(90, 180, 180, 200), 1.2f)
            { DashStyle = DashStyle.Dash, CustomEndCap = new AdjustableArrowCap(4, 4) })
            {
                var parContador = new Dictionary<string, int>();

                foreach (var est in _nodosAFN)
                {
                    if (!_posNodos.ContainsKey(est.Id)) continue;
                    var origen = _posNodos[est.Id];

                    foreach (var t in est.Transiciones)
                    {
                        if (!_posNodos.ContainsKey(t.Destino.Id)) continue;
                        var destino = _posNodos[t.Destino.Id];

                        string key = est.Id + "-" + t.Destino.Id;
                        if (!parContador.ContainsKey(key)) parContador[key] = 0;
                        int offsetIdx = parContador[key];
                        parContador[key]++;

                        string etq = t.EsEpsilon ? "ε" : t.Simbolo.ToString();
                        Color colorEtq = t.EsEpsilon ? Color.FromArgb(160, 160, 160) : C_Naranja;
                        var pen = t.EsEpsilon ? penE : penN;

                        if (est.Id == t.Destino.Id)
                            DibujarAutoBucle(g, pen, origen, etq, colorEtq);
                        else
                            DibujarFlecha(g, pen, origen, destino, etq, colorEtq, offsetIdx);
                    }
                }
            }

            foreach (var est in _nodosAFN)
            {
                if (!_posNodos.ContainsKey(est.Id)) continue;
                DibujarNodo(g, est, _posNodos[est.Id]);
            }

            if (_posNodos.ContainsKey(_afnActual.Inicio.Id))
            {
                var ini = _posNodos[_afnActual.Inicio.Id];
                using (var penIni = new Pen(C_Verde, 2f) { CustomEndCap = new AdjustableArrowCap(5, 5) })
                    g.DrawLine(penIni, ini.X - R - 32, ini.Y, ini.X - R - 2, ini.Y);
            }
        }

        private void DibujarNodo(Graphics g, Estado est, PointF pos)
        {
            var rect = new RectangleF(pos.X - R, pos.Y - R, R * 2, R * 2);

            bool esInicio = (est.Id == _afnActual.Inicio.Id);
            bool esAceptacion = est.EsAceptacion;

            using (var sh = new SolidBrush(Color.FromArgb(55, 0, 0, 0)))
                g.FillEllipse(sh, rect.X + 2, rect.Y + 3, rect.Width, rect.Height);

            Color relleno = esAceptacion ? Color.FromArgb(55, 104, 211, 145)
                          : esInicio ? Color.FromArgb(55, 99, 179, 237)
                                         : Color.FromArgb(45, 55, 55, 75);
            using (var br = new SolidBrush(relleno))
                g.FillEllipse(br, rect);

            Color colorBorde = esAceptacion ? C_Verde : esInicio ? C_Acento : C_Borde;
            float grosor = (esAceptacion || esInicio) ? 2.5f : 1.5f;
            using (var pen = new Pen(colorBorde, grosor))
                g.DrawEllipse(pen, rect);

            if (esAceptacion)
            {
                var inner = new RectangleF(pos.X - R + 5, pos.Y - R + 5, (R - 5) * 2, (R - 5) * 2);
                using (var pen = new Pen(C_Verde, 1.5f))
                    g.DrawEllipse(pen, inner);
            }

            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using (var br = new SolidBrush(C_Texto))
                g.DrawString("q" + est.Id, F_NodeAFN, br, pos.X, pos.Y, sf);
        }

        private void DibujarFlecha(Graphics g, Pen pen, PointF origen, PointF destino,
                                   string etiqueta, Color colorLabel, int offsetIdx)
        {
            float dx = destino.X - origen.X;
            float dy = destino.Y - origen.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;

            float ux = dx / len, uy = dy / len;
            float nx = -uy, ny = ux;

            float curva = offsetIdx * 22f;

            PointF p0 = new PointF(origen.X + ux * R + nx * curva,
                                   origen.Y + uy * R + ny * curva);
            PointF p1 = new PointF(destino.X - ux * R + nx * curva,
                                   destino.Y - uy * R + ny * curva);

            if (Math.Abs(curva) > 1)
            {
                PointF ctrl = new PointF(
                    (p0.X + p1.X) / 2f + nx * 28f * (offsetIdx == 0 ? 1 : offsetIdx),
                    (p0.Y + p1.Y) / 2f + ny * 28f * (offsetIdx == 0 ? 1 : offsetIdx));
                g.DrawBezier(pen, p0, ctrl, ctrl, p1);
                using (var br = new SolidBrush(colorLabel))
                    g.DrawString(etiqueta, F_NodeAFN, br, ctrl.X + 4, ctrl.Y - 14);
            }
            else
            {
                g.DrawLine(pen, p0, p1);
                PointF mid = new PointF((p0.X + p1.X) / 2f + nx * 14f,
                                        (p0.Y + p1.Y) / 2f + ny * 14f - 6f);
                using (var br = new SolidBrush(colorLabel))
                    g.DrawString(etiqueta, F_NodeAFN, br, mid);
            }
        }

        private void DibujarAutoBucle(Graphics g, Pen pen, PointF pos, string etiqueta, Color colorLabel)
        {
            var rect = new RectangleF(pos.X - 12, pos.Y - R - 36, 42, 36);
            g.DrawArc(pen, rect, 200, 280);
            using (var br = new SolidBrush(colorLabel))
                g.DrawString(etiqueta, F_NodeAFN, br, pos.X + 14, pos.Y - R - 30);
        }

        private void BtnConstruir_Click(object sender, EventArgs e)
        {
            string regex = _txtRegex.Text.Trim();
            if (string.IsNullOrEmpty(regex)) { Status("Ingresa una expresión regular primero.", C_Naranja); return; }

            try
            {
                var th = new Thompson();
                _afnActual = th.Construir(regex);

                _afnsDefinidos.RemoveAll(x => x.Nombre == regex);
                _afnsDefinidos.Add((regex, _afnActual));

                CalcularPosicionesAFN();
                _panelAFN.Invalidate();
                ActivarTab(3);

                Status($"✔ AFN construido · {regex}  |  Estados: {_afnActual.ObtenerTodosLosEstados().Count}", C_Verde);
            }
            catch (Exception ex)
            {
                _afnActual = null;
                _posNodos.Clear();
                _panelAFN.Invalidate();
                Status($"✗ Error en expresión regular: {ex.Message}", C_Rojo);
            }
        }

        private void BtnAnalizar_Click(object sender, EventArgs e)
        {
            string codigo = _txtCodigo.Text;
            if (string.IsNullOrEmpty(codigo)) { Status("Ingresa el código o cadena a analizar.", C_Naranja); return; }

            try
            {
                var m = new Motor(_afnsDefinidos);
                m.Analizar(codigo);

                LlenarTokens(m.Tokens);
                LlenarTabla(m.TablaSimbolos);
                LlenarErrores(m.Errores);

                ActivarTab(m.Errores.Count > 0 ? 2 : 0);
                Status(
                    $"✔ Análisis completado  |  Tokens: {m.Tokens.Count}  ·  Errores: {m.Errores.Count}  ·  Tabla: {m.TablaSimbolos.Count}",
                    m.Errores.Count > 0 ? C_Naranja : C_Verde);
            }
            catch (Exception ex)
            {
                Status($"✗ Error inesperado: {ex.Message}", C_Rojo);
            }
        }

        private void BtnLimpiar_Click(object sender, EventArgs e)
        {
            _gridTokens.Rows.Clear();
            _gridTabla.Rows.Clear();
            _gridErrores.Rows.Clear();
            _txtCodigo.Clear();
            _txtRegex.Clear();
            _afnActual = null;
            _posNodos.Clear();
            _nodosAFN.Clear();
            _panelAFN.Invalidate();
            _afnsDefinidos.Clear();
            ActivarTab(0);
            Status("Limpiado. Listo para un nuevo análisis.", C_TextoSub);
        }


        private void LlenarTokens(List<Token> tokens)
        {
            _gridTokens.Rows.Clear();
            foreach (var t in tokens)
            {
                int idx = _gridTokens.Rows.Add(t.Lexema, t.Tipo.ToString(), t.Valor, t.Fila, t.Columna);

                Color bg;
                if (t.Tipo == TipoToken.PalabraReservada) bg = Color.FromArgb(45, 99, 179, 237);
                else if (t.Tipo == TipoToken.Numero) bg = Color.FromArgb(45, 251, 191, 36);
                else if (t.Tipo == TipoToken.Simbolo) bg = Color.FromArgb(25, 113, 128, 150);
                else if (t.Tipo == TipoToken.Cadena) bg = Color.FromArgb(45, 104, 211, 145);
                else bg = Color.Empty;

                if (bg != Color.Empty)
                    _gridTokens.Rows[idx].DefaultCellStyle.BackColor = bg;
            }
        }

        private void LlenarTabla(List<EntradaTablaSimbolos> tabla)
        {
            _gridTabla.Rows.Clear();
            foreach (var en in tabla)
                _gridTabla.Rows.Add(en.Lexema, en.Tipo, en.Valor, en.Fila, en.Columna);
        }

        private void LlenarErrores(List<ErrorLexico> errores)
        {
            _gridErrores.Rows.Clear();
            foreach (var err in errores)
            {
                int idx = _gridErrores.Rows.Add(err.CaracterProblema, err.Mensaje, err.Fila, err.Columna);
                _gridErrores.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(50, 252, 129, 129);
                _gridErrores.Rows[idx].DefaultCellStyle.ForeColor = C_Rojo;
            }
        }

        private DataGridView MkGrid((string h, int w)[] cols)
        {
            var gv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = C_Tarjeta,
                GridColor = C_Borde,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                Font = F_Mono,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = C_Tarjeta,
                    ForeColor = C_Texto,
                    SelectionBackColor = Color.FromArgb(70, 99, 179, 237),
                    SelectionForeColor = C_Texto,
                    Padding = new Padding(4, 5, 4, 5)
                },
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = C_Panel,
                    ForeColor = C_Acento,
                    Font = F_Label,
                    Alignment = DataGridViewContentAlignment.MiddleLeft,
                    Padding = new Padding(6, 4, 4, 4)
                },
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 26 },
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
                { BackColor = Color.FromArgb(30, 30, 44) }
            };

            foreach (var (h, w) in cols)
                gv.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = h,
                    Width = w,
                    MinimumWidth = 40,
                    SortMode = DataGridViewColumnSortMode.Automatic,
                    AutoSizeMode = DataGridViewAutoSizeColumnMode.None
                });

            return gv;
        }

        private Panel WrapInPanel(Control ctrl)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = C_Tarjeta };
            ctrl.Dock = DockStyle.Fill;
            p.Controls.Add(ctrl);
            return p;
        }

        private Panel BorderWrap(Control inner)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = C_Borde, Padding = new Padding(1) };
            inner.Dock = DockStyle.Fill;
            p.Controls.Add(inner);
            return p;
        }

        private Button MkBtn(string text, Color bg)
        {
            var b = new Button
            {
                Dock = DockStyle.Fill,
                Text = text,
                Font = F_Boton,
                BackColor = bg,
                ForeColor = C_Fondo,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 4, 4, 0)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(bg, 0.2f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(bg, 0.05f);
            return b;
        }

        private Label MkLabel(string text, Color color) => new Label
        {
            Text = text,
            Font = F_Label,
            ForeColor = color,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(0, 8, 0, 2)
        };

        private void Status(string msg, Color color)
        {
            _lblStatus.Text = msg;
            _lblStatus.ForeColor = color;
        }
    }
}