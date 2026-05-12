using System.Collections.Generic;

namespace AnalizadorLexico.Core
{


    public class Estado
    {
        private static int _contadorGlobal = 0;

        public int Id { get; }
        public bool EsAceptacion { get; set; }

        public List<Transicion> Transiciones { get; }

        public Estado()
        {
            Id = _contadorGlobal++;
            EsAceptacion = false;
            Transiciones = new List<Transicion>();
        }

        public static void ReiniciarContador() => _contadorGlobal = 0;

        public override string ToString() => $"q{Id}";
    }


    public class Transicion
    {
        public char Simbolo { get; }     
        public Estado Destino { get; }

        public Transicion(char simbolo, Estado destino)
        {
            Simbolo = simbolo;
            Destino = destino;
        }

        public bool EsEpsilon => Simbolo == '\0';
        public override string ToString() => EsEpsilon ? $"ε → {Destino}" : $"'{Simbolo}' → {Destino}";
    }


    public class AFN
    {
        public Estado Inicio { get; }
        public Estado Fin { get; }

        public AFN(Estado inicio, Estado fin)
        {
            Inicio = inicio;
            Fin = fin;
            Fin.EsAceptacion = true;
        }

        public List<Estado> ObtenerTodosLosEstados()
        {
            var visitados = new List<Estado>();
            var cola = new Queue<Estado>();
            cola.Enqueue(Inicio);

            while (cola.Count > 0)
            {
                var actual = cola.Dequeue();
                if (visitados.Contains(actual)) continue;
                visitados.Add(actual);

                foreach (var t in actual.Transiciones)
                    if (!visitados.Contains(t.Destino))
                        cola.Enqueue(t.Destino);
            }
            return visitados;
        }
    }

    public enum TipoToken
    {
        Identificador,
        Numero,
        PalabraReservada,
        Simbolo,
        Cadena,         
        Desconocido
    }


    public class Token
    {
        public string Lexema { get; set; }
        public TipoToken Tipo { get; set; }
        public string Valor { get; set; }  
        public int Fila { get; set; }
        public int Columna { get; set; }

        public Token(string lexema, TipoToken tipo, int fila, int columna)
        {
            Lexema = lexema;
            Tipo = tipo;
            Valor = lexema;   
            Fila = fila;
            Columna = columna;
        }

        public override string ToString() =>
            $"[{Tipo}] '{Lexema}' — Fila {Fila}, Col {Columna}";
    }

    public class ErrorLexico
    {
        public string Mensaje { get; set; }
        public string CaracterProblema { get; set; }
        public int Fila { get; set; }
        public int Columna { get; set; }

        public ErrorLexico(string mensaje, string caracterProblema, int fila, int columna)
        {
            Mensaje = mensaje;
            CaracterProblema = caracterProblema;
            Fila = fila;
            Columna = columna;
        }

        public override string ToString() =>
            $"ERROR en Fila {Fila}, Col {Columna}: {Mensaje} ('{CaracterProblema}')";
    }

 
    public class EntradaTablaSimbolos
    {
        public string Lexema { get; set; }
        public string Tipo { get; set; }
        public string Valor { get; set; }
        public int Fila { get; set; }
        public int Columna { get; set; }

        public EntradaTablaSimbolos(string lexema, string tipo, string valor, int fila, int columna)
        {
            Lexema = lexema;
            Tipo = tipo;
            Valor = valor;
            Fila = fila;
            Columna = columna;
        }
    }
}
