using System.Collections.Generic;
using System.Text;

namespace AnalizadorLexico.Core
{
    public class AnalizadorLexico
    {

        private static readonly HashSet<string> _palabrasReservadas = new HashSet<string>
        {
            "if", "else", "while", "for", "do", "return",
            "int", "float", "double", "string", "bool", "char",
            "void", "class", "new", "true", "false", "null",
            "public", "private", "protected", "static", "const",
            "var", "let", "function", "import", "export", "switch",
            "case", "break", "continue", "try", "catch", "finally"
        };


        private static readonly HashSet<char> _simbolosSimples = new HashSet<char>
        {
            '+', '-', '*', '/', '%', '=', '<', '>', '!',
            '&', '|', '^', '~', '(', ')', '{', '}', '[', ']',
            ';', ',', '.', ':', '?', '@', '#', '$', '\\'
        };


        public List<Token> Tokens { get; private set; }
        public List<ErrorLexico> Errores { get; private set; }
        public List<EntradaTablaSimbolos> TablaSimbolos { get; private set; }

        private readonly List<(string Nombre, AFN Automata)> _afnsUsuario;


        private string _entrada;
        private int _pos;
        private int _fila;
        private int _columna;

        public AnalizadorLexico(List<(string Nombre, AFN Automata)> afnsUsuario = null)
        {
            _afnsUsuario = afnsUsuario ?? new List<(string, AFN)>();
            Tokens = new List<Token>();
            Errores = new List<ErrorLexico>();
            TablaSimbolos = new List<EntradaTablaSimbolos>();
        }


        public void Analizar(string entrada)
        {
            _entrada = entrada ?? string.Empty;
            _pos = 0;
            _fila = 1;
            _columna = 1;

            Tokens.Clear();
            Errores.Clear();
            TablaSimbolos.Clear();

            while (_pos < _entrada.Length)
            {
                char actual = _entrada[_pos];

                if (actual == '\n')
                {
                    _fila++;
                    _columna = 1;
                    _pos++;
                    continue;
                }

                if (actual == '\r')
                {
                    _pos++;
                    continue;
                }

                if (actual == ' ' || actual == '\t')
                {
                    _columna++;
                    _pos++;
                    continue;
                }

                if (actual == '/' && Peek(1) == '/')
                {
                    SaltarComentarioLinea();
                    continue;
                }

                if (actual == '/' && Peek(1) == '*')
                {
                    SaltarComentarioBloque();
                    continue;
                }

                if (actual == '"' || actual == '\'')
                {
                    LeerCadenaLiteral(actual);
                    continue;
                }

                if (EsDigito(actual))
                {
                    LeerNumero();
                    continue;
                }

                if (EsLetra(actual) || actual == '_')
                {
                    LeerIdentificadorOReservada();
                    continue;
                }

                if (EsInicioOperadorDoble(actual))
                {
                    LeerOperadorDoble();
                    continue;
                }

                if (_simbolosSimples.Contains(actual))
                {
                    RegistrarToken(actual.ToString(), TipoToken.Simbolo, _fila, _columna);
                    _pos++;
                    _columna++;
                    continue;
                }

                RegistrarError(
                    $"Carácter no válido '{actual}' (ASCII {(int)actual})",
                    actual.ToString(), _fila, _columna);
                _pos++;
                _columna++;
            }
        }

        private void LeerNumero()
        {
            int filaInicio = _fila;
            int colInicio = _columna;
            var sb = new StringBuilder();
            bool esDecimal = false;

            while (_pos < _entrada.Length && EsDigito(_entrada[_pos]))
            {
                sb.Append(_entrada[_pos]);
                _pos++;
                _columna++;
            }

            if (_pos < _entrada.Length && _entrada[_pos] == '.' && EsDigito(Peek(1)))
            {
                esDecimal = true;
                sb.Append('.');
                _pos++;
                _columna++;

                while (_pos < _entrada.Length && EsDigito(_entrada[_pos]))
                {
                    sb.Append(_entrada[_pos]);
                    _pos++;
                    _columna++;
                }
            }

            if (_pos < _entrada.Length && EsLetra(_entrada[_pos]))
            {
                while (_pos < _entrada.Length && (EsLetra(_entrada[_pos]) || EsDigito(_entrada[_pos])))
                {
                    sb.Append(_entrada[_pos]);
                    _pos++;
                    _columna++;
                }
                RegistrarError(
                    $"Token mal formado '{sb}': número seguido de letras sin separador",
                    sb.ToString(), filaInicio, colInicio);
                return;
            }

            var token = new Token(sb.ToString(), TipoToken.Numero, filaInicio, colInicio)
            {
                Valor = esDecimal ? sb.ToString() : sb.ToString()
            };

            AgregarToken(token);
        }

        private void LeerIdentificadorOReservada()
        {
            int filaInicio = _fila;
            int colInicio = _columna;
            var sb = new StringBuilder();

            while (_pos < _entrada.Length && (EsLetra(_entrada[_pos]) || EsDigito(_entrada[_pos]) || _entrada[_pos] == '_'))
            {
                sb.Append(_entrada[_pos]);
                _pos++;
                _columna++;
            }

            string lexema = sb.ToString();
            TipoToken tipo = _palabrasReservadas.Contains(lexema.ToLower())
                ? TipoToken.PalabraReservada
                : TipoToken.Identificador;

            if (tipo == TipoToken.Identificador && _afnsUsuario.Count > 0)
                tipo = ValidarContraAFNsUsuario(lexema);

            AgregarToken(new Token(lexema, tipo, filaInicio, colInicio));
        }

        private void LeerCadenaLiteral(char delimitador)
        {
            int filaInicio = _fila;
            int colInicio = _columna;
            var sb = new StringBuilder();
            sb.Append(delimitador);
            _pos++;
            _columna++;

            while (_pos < _entrada.Length)
            {
                char c = _entrada[_pos];

                if (c == '\n' || c == '\r')
                {
                    RegistrarError(
                        $"Cadena sin cerrar (faltó '{delimitador}')",
                        sb.ToString(), filaInicio, colInicio);
                    return;
                }

                if (c == '\\' && _pos + 1 < _entrada.Length)
                {
                    sb.Append(c);
                    sb.Append(_entrada[_pos + 1]);
                    _pos += 2;
                    _columna += 2;
                    continue;
                }

                sb.Append(c);
                _pos++;
                _columna++;

                if (c == delimitador)
                    break;
            }

            AgregarToken(new Token(sb.ToString(), TipoToken.Cadena, filaInicio, colInicio));
        }

        private void LeerOperadorDoble()
        {
            int filaInicio = _fila;
            int colInicio = _columna;
            char a = _entrada[_pos];
            char b = Peek(1);
            string op = $"{a}{b}";

            _pos += 2;
            _columna += 2;
            AgregarToken(new Token(op, TipoToken.Simbolo, filaInicio, colInicio));
        }

        private void SaltarComentarioLinea()
        {
            while (_pos < _entrada.Length && _entrada[_pos] != '\n')
                _pos++;
        }

        private void SaltarComentarioBloque()
        {
            _pos += 2;
            _columna += 2;

            while (_pos < _entrada.Length)
            {
                if (_entrada[_pos] == '*' && Peek(1) == '/')
                {
                    _pos += 2;
                    _columna += 2;
                    return;
                }
                if (_entrada[_pos] == '\n') { _fila++; _columna = 1; }
                else _columna++;
                _pos++;
            }

            RegistrarError("Comentario de bloque sin cerrar ('*/' faltante)", "/*", _fila, _columna);
        }


        private TipoToken ValidarContraAFNsUsuario(string lexema)
        {
            foreach (var (nombre, automata) in _afnsUsuario)
                if (Thompson.Acepta(automata, lexema))
                    return TipoToken.Identificador;

            return TipoToken.Identificador;
        }

        private char Peek(int offset)
        {
            int idx = _pos + offset;
            return idx < _entrada.Length ? _entrada[idx] : '\0';
        }

        private static bool EsLetra(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

        private static bool EsDigito(char c) =>
            c >= '0' && c <= '9';

        private static bool EsInicioOperadorDoble(char c) =>
            c == '=' || c == '!' || c == '<' || c == '>' || c == '&' || c == '|';

        private bool SiguienteEsIgual() => Peek(1) == '=';
        private bool SiguienteEsMismo(char c) => Peek(1) == c;

        private static readonly HashSet<string> _operadoresDobles = new HashSet<string>
        {
            "==", "!=", "<=", ">=", "&&", "||", "++", "--",
            "+=", "-=", "*=", "/=", "->", "=>", "::"
        };

        private bool EsInicioOperadorDoble2(char a)
        {
            char b = Peek(1);
            return _operadoresDobles.Contains($"{a}{b}");
        }

        private void RegistrarToken(string lexema, TipoToken tipo, int fila, int col)
        {
            AgregarToken(new Token(lexema, tipo, fila, col));
        }

        private void AgregarToken(Token token)
        {
            Tokens.Add(token);
            TablaSimbolos.Add(new EntradaTablaSimbolos(
                token.Lexema,
                token.Tipo.ToString(),
                token.Valor,
                token.Fila,
                token.Columna));
        }

        private void RegistrarError(string mensaje, string caracterProblema, int fila, int col)
        {
            Errores.Add(new ErrorLexico(mensaje, caracterProblema, fila, col));
        }
    }
}
