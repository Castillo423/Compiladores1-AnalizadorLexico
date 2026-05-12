using System;
using System.Collections.Generic;

namespace AnalizadorLexico.Core
{
    public class Thompson
    {
        private string _regex;
        private int _pos;

        public AFN Construir(string regex)
        {
            if (string.IsNullOrEmpty(regex))
                throw new ArgumentException("La expresión regular no puede estar vacía.");

            Estado.ReiniciarContador(); 
            _regex = regex;
            _pos = 0;

            var afn = ParseUnion();

            if (_pos != _regex.Length)
                throw new FormatException(
                    $"Expresión irregular: carácter inesperado '{_regex[_pos]}' en posición {_pos}.");

            return afn;
        }

        private AFN ParseUnion()
        {
            var izq = ParseConcat();

            while (_pos < _regex.Length && _regex[_pos] == '|')
            {
                _pos++;                       
                var der = ParseConcat();
                izq = Unir(izq, der);
            }

            return izq;
        }

        private AFN ParseConcat()
        {
            var resultado = ParseClosure();

            while (_pos < _regex.Length
                   && _regex[_pos] != '|'
                   && _regex[_pos] != ')')
            {
                var der = ParseClosure();
                resultado = Concatenar(resultado, der);
            }

            return resultado;
        }

        private AFN ParseClosure()
        {
            var afn = ParseAtom();

            while (_pos < _regex.Length)
            {
                char c = _regex[_pos];
                if (c == '*') { _pos++; afn = KleeneStar(afn); }
                else if (c == '+') { _pos++; afn = KleenePlus(afn); }
                else if (c == '?') { _pos++; afn = Opcional(afn); }
                else break;
            }

            return afn;
        }

        private AFN ParseAtom()
        {
            if (_pos >= _regex.Length)
                throw new FormatException("Se esperaba un carácter o '(' pero se encontró el final de la expresión.");

            char c = _regex[_pos];

            if (c == '(')
            {
                _pos++;                        
                var afn = ParseUnion();

                if (_pos >= _regex.Length || _regex[_pos] != ')')
                    throw new FormatException("Falta el ')' de cierre.");

                _pos++;                       
                return afn;
            }

            if (c == '\\')
            {
                _pos++;
                if (_pos >= _regex.Length)
                    throw new FormatException("Secuencia de escape incompleta al final.");
                char escaped = _regex[_pos];
                _pos++;
                return SimboloBasico(escaped);
            }

            _pos++;
            return SimboloBasico(c);
        }


        private static AFN SimboloBasico(char c)
        {
            var inicio = new Estado();
            var fin = new Estado();
            inicio.Transiciones.Add(new Transicion(c, fin));
            return new AFN(inicio, fin);
        }

        private static AFN Concatenar(AFN a, AFN b)
        {
            a.Fin.EsAceptacion = false;
            a.Fin.Transiciones.Add(new Transicion('\0', b.Inicio));
            return new AFN(a.Inicio, b.Fin);
        }

        private static AFN Unir(AFN a, AFN b)
        {
            var inicio = new Estado();
            var fin = new Estado();

            inicio.Transiciones.Add(new Transicion('\0', a.Inicio));
            inicio.Transiciones.Add(new Transicion('\0', b.Inicio));

            a.Fin.EsAceptacion = false;
            b.Fin.EsAceptacion = false;
            a.Fin.Transiciones.Add(new Transicion('\0', fin));
            b.Fin.Transiciones.Add(new Transicion('\0', fin));

            return new AFN(inicio, fin);
        }

        private static AFN KleeneStar(AFN a)
        {
            var inicio = new Estado();
            var fin = new Estado();

            inicio.Transiciones.Add(new Transicion('\0', a.Inicio));
            inicio.Transiciones.Add(new Transicion('\0', fin));

            a.Fin.EsAceptacion = false;
            a.Fin.Transiciones.Add(new Transicion('\0', a.Inicio));
            a.Fin.Transiciones.Add(new Transicion('\0', fin));

            return new AFN(inicio, fin);
        }

        private static AFN KleenePlus(AFN a)
        {

            var inicio = new Estado();
            var fin = new Estado();

            inicio.Transiciones.Add(new Transicion('\0', a.Inicio));

            a.Fin.EsAceptacion = false;
            a.Fin.Transiciones.Add(new Transicion('\0', a.Inicio));
            a.Fin.Transiciones.Add(new Transicion('\0', fin));

            return new AFN(inicio, fin);
        }


        private static AFN Opcional(AFN a)
        {
            var inicio = new Estado();
            var fin = new Estado();

            inicio.Transiciones.Add(new Transicion('\0', a.Inicio));
            inicio.Transiciones.Add(new Transicion('\0', fin));   

            a.Fin.EsAceptacion = false;
            a.Fin.Transiciones.Add(new Transicion('\0', fin));

            return new AFN(inicio, fin);
        }


        public static HashSet<Estado> EpsilonCierre(IEnumerable<Estado> estados)
        {
            var cierre = new HashSet<Estado>();
            var pila = new Stack<Estado>(estados);

            while (pila.Count > 0)
            {
                var est = pila.Pop();
                if (cierre.Contains(est)) continue;
                cierre.Add(est);

                foreach (var t in est.Transiciones)
                    if (t.EsEpsilon && !cierre.Contains(t.Destino))
                        pila.Push(t.Destino);
            }

            return cierre;
        }

        public static HashSet<Estado> Mover(IEnumerable<Estado> estados, char simbolo)
        {
            var resultado = new HashSet<Estado>();
            foreach (var est in estados)
                foreach (var t in est.Transiciones)
                    if (!t.EsEpsilon && t.Simbolo == simbolo)
                        resultado.Add(t.Destino);
            return resultado;
        }


        public static bool Acepta(AFN afn, string cadena)
        {
            var actuales = EpsilonCierre(new[] { afn.Inicio });

            foreach (char c in cadena)
            {
                var siguientes = Mover(actuales, c);
                actuales = EpsilonCierre(siguientes);
                if (actuales.Count == 0) return false;
            }

            foreach (var est in actuales)
                if (est.EsAceptacion) return true;

            return false;
        }

        public static string DescribirAFN(AFN afn)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Estado inicial : {afn.Inicio}");
            sb.AppendLine($"Estado final   : {afn.Fin}");
            sb.AppendLine("Transiciones:");

            foreach (var estado in afn.ObtenerTodosLosEstados())
            {
                foreach (var t in estado.Transiciones)
                {
                    string simbolo = t.EsEpsilon ? "ε" : t.Simbolo.ToString();
                    sb.AppendLine($"  {estado} --[{simbolo}]--> {t.Destino}");
                }
            }

            return sb.ToString();
        }
    }
}
