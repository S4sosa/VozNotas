using SQLite;

namespace VozNotas.Models
{
    public class Nota
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Texto { get; set; } = "";
    }
}