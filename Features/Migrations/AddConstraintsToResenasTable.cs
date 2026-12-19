using FluentMigrator;

[Migration(202612140001)]
public class AddConstraintsToResenasTable : Migration
{
    public override void Up()
    {
        // Eliminar reseñas vacías o nulas existentes antes de aplicar NOT NULL
        Execute.Sql("DELETE FROM resenas WHERE comentario IS NULL OR TRIM(comentario) = '';");

        // Conservar solo la reseña más reciente si existen duplicados por usuario y juego
        Execute.Sql("""
            DELETE r1 FROM resenas r1
            INNER JOIN resenas r2
                ON r1.id_usuario = r2.id_usuario
               AND r1.id_juego = r2.id_juego
               AND r1.id_resena < r2.id_resena;
            """);

        Alter.Column("comentario")
            .OnTable("resenas")
            .AsString(int.MaxValue)
            .NotNullable();

        Create.UniqueConstraint("UQ_resenas_usuario_juego")
            .OnTable("resenas")
            .Columns("id_usuario", "id_juego");
    }

    public override void Down()
    {
        Delete.UniqueConstraint("UQ_resenas_usuario_juego")
            .FromTable("resenas");

        Alter.Column("comentario")
            .OnTable("resenas")
            .AsString(int.MaxValue)
            .Nullable();
    }
}
