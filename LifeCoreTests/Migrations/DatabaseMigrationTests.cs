using LifeCore.Data;
using LifeCore.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace LifeCoreTests.Migrations;

/// <summary>
/// Verifica le operazioni definite nelle migration EF Core.
/// </summary>
public class DatabaseMigrationTests
{
    #region Iniziale
    [Fact]
    public void Iniziale_BuildTargetModel_ContieneModelloAtteso()
    {
        IModel model = BuildTargetModel(new Iniziale());

        IEntityType? fatturaLuce =
            model.FindEntityType(
                "GestioneSpese.Domain.Entities.FatturaLuce");

        Assert.NotNull(fatturaLuce);

        Assert.NotNull(fatturaLuce.FindProperty("Id"));
        Assert.NotNull(fatturaLuce.FindProperty("Importo"));
        Assert.NotNull(fatturaLuce.FindProperty("DataEmissione"));
        Assert.NotNull(fatturaLuce.FindProperty("DataScadenza"));
        Assert.NotNull(fatturaLuce.FindProperty("Pagata"));
        Assert.NotNull(fatturaLuce.FindProperty("Note"));
    }
    /// <summary>
    /// Verifica che la migration iniziale crei correttamente
    /// la tabella FatturaLuce e le relative colonne.
    /// </summary>
    [Fact]
    public void Iniziale_Up_CreaTabellaFatturaLuce()
    {
        IReadOnlyList<MigrationOperation> operations =
            InvokeUp(new Iniziale());

        CreateTableOperation table = Assert.Single(
            operations.OfType<CreateTableOperation>());

        Assert.Equal("FatturaLuce", table.Name);

        Assert.Contains(
            table.Columns,
            column => column.Name == "Id" &&
                      column.ClrType == typeof(int) &&
                      !column.IsNullable);

        Assert.Contains(
            table.Columns,
            column => column.Name == "Importo" &&
                      column.ClrType == typeof(decimal) &&
                      !column.IsNullable &&
                      column.Precision == 18 &&
                      column.Scale == 2);

        Assert.Contains(
            table.Columns,
            column => column.Name == "DataEmissione" &&
                      column.ClrType == typeof(DateOnly) &&
                      !column.IsNullable);

        Assert.Contains(
            table.Columns,
            column => column.Name == "DataScadenza" &&
                      column.ClrType == typeof(DateOnly) &&
                      !column.IsNullable);

        Assert.Contains(
            table.Columns,
            column => column.Name == "Pagata" &&
                      column.ClrType == typeof(bool) &&
                      !column.IsNullable);

        Assert.Contains(
            table.Columns,
            column => column.Name == "Note" &&
                      column.ClrType == typeof(string) &&
                      column.IsNullable &&
                      column.MaxLength == 500);

        Assert.Contains(
            table.PrimaryKey!.Columns,
            column => column == "Id");

        Assert.Equal("PK_FatturaLuce", table.PrimaryKey.Name);
    }

    /// <summary>
    /// Verifica che il rollback della migration iniziale
    /// elimini la tabella FatturaLuce.
    /// </summary>
    [Fact]
    public void Iniziale_Down_EliminaTabellaFatturaLuce()
    {
        IReadOnlyList<MigrationOperation> operations =
            InvokeDown(new Iniziale());

        DropTableOperation operation =
            Assert.Single(operations.OfType<DropTableOperation>());

        Assert.Equal("FatturaLuce", operation.Name);
    }

    #endregion

    #region Helpers
    private static IModel BuildTargetModel(Migration migration)
    {
        var modelBuilder = new ModelBuilder(new ConventionSet());

        InvokeProtectedMethod(
            migration,
            "BuildTargetModel",
            modelBuilder);

        return (IModel)modelBuilder.Model;
    }
    private static IReadOnlyList<MigrationOperation> InvokeUp(
        Migration migration)
    {
        var migrationBuilder = new MigrationBuilder("SqlServer");

        InvokeProtectedMethod(
            migration,
            "Up",
            migrationBuilder);

        return migrationBuilder.Operations;
    }

    private static IReadOnlyList<MigrationOperation> InvokeDown(
        Migration migration)
    {
        var migrationBuilder = new MigrationBuilder("SqlServer");

        InvokeProtectedMethod(
            migration,
            "Down",
            migrationBuilder);

        return migrationBuilder.Operations;
    }

    private static void InvokeProtectedMethod(
        object instance,
        string methodName,
        object argument)
    {
        var methodInfo = instance.GetType().GetMethod(
            methodName,
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);

        Assert.NotNull(methodInfo);

        methodInfo!.Invoke(instance, [argument]);
    }

    #endregion
    
    #region MeseUnicoPerFattura
    
    /// <summary>
    /// Verifica che il modello generato dalla migration contenga
    /// MeseRiferimento come colonna calcolata con indice univoco.
    /// </summary>
    [Fact]
    public void MeseUnicoPerFattura_BuildTargetModel_ContieneMeseRiferimento()
    {
        IModel model = BuildTargetModel(new MeseUnicoPerFattura());

        IEntityType? fatturaLuce =
            model.FindEntityType(
                "GestioneSpese.Domain.Entities.FatturaLuce");

        Assert.NotNull(fatturaLuce);

        IProperty? meseRiferimento =
            fatturaLuce.FindProperty("MeseRiferimento");

        Assert.NotNull(meseRiferimento);
        Assert.Equal(typeof(DateOnly), meseRiferimento.ClrType);
        Assert.Equal("date", meseRiferimento.GetColumnType());

        Assert.Equal(
            "DATEFROMPARTS(YEAR([DataEmissione]), MONTH([DataEmissione]), 1)",
            meseRiferimento.GetComputedColumnSql());

        IIndex? index = fatturaLuce
            .GetIndexes()
            .SingleOrDefault(i =>
                i.Properties.Any(p =>
                    p.Name == "MeseRiferimento"));

        Assert.NotNull(index);
        Assert.True(index.IsUnique);
    }
    /// <summary>
    /// Verifica che la migration aggiunga la colonna calcolata
    /// MeseRiferimento e il relativo indice univoco.
    /// </summary>
    [Fact]
    public void MeseUnicoPerFattura_Up_AggiungeMeseRiferimentoEIndiceUnico()
    {
        IReadOnlyList<MigrationOperation> operations =
            InvokeUp(new MeseUnicoPerFattura());

        AddColumnOperation column = Assert.Single(
            operations.OfType<AddColumnOperation>());

        Assert.Equal("FatturaLuce", column.Table);
        Assert.Equal("MeseRiferimento", column.Name);
        Assert.Equal(typeof(DateOnly), column.ClrType);
        Assert.False(column.IsNullable);
        Assert.Equal(
            "DATEFROMPARTS(YEAR([DataEmissione]), MONTH([DataEmissione]), 1)",
            column.ComputedColumnSql);
        Assert.True(column.IsStored);

        CreateIndexOperation index = Assert.Single(
            operations.OfType<CreateIndexOperation>());

        Assert.Equal("FatturaLuce", index.Table);
        Assert.Equal("IX_FatturaLuce_MeseRiferimento", index.Name);
        Assert.Equal(["MeseRiferimento"], index.Columns);
        Assert.True(index.IsUnique);
    }

    /// <summary>
    /// Verifica che il rollback elimini l'indice e la colonna
    /// MeseRiferimento.
    /// </summary>
    [Fact]
    public void MeseUnicoPerFattura_Down_RimuoveMeseRiferimentoEIndice()
    {
        IReadOnlyList<MigrationOperation> operations =
            InvokeDown(new MeseUnicoPerFattura());

        DropIndexOperation index = Assert.Single(
            operations.OfType<DropIndexOperation>());

        Assert.Equal("FatturaLuce", index.Table);
        Assert.Equal(
            "IX_FatturaLuce_MeseRiferimento",
            index.Name);

        DropColumnOperation column = Assert.Single(
            operations.OfType<DropColumnOperation>());

        Assert.Equal("FatturaLuce", column.Table);
        Assert.Equal("MeseRiferimento", column.Name);
    }

    #endregion
    
    #region AggiuntaMeseRiferimento
    /// <summary>
    /// Verifica che il modello generato dalla migration contenga
    /// Anno e Mese, l'indice composto univoco e il vincolo sul mese.
    /// </summary>
    [Fact]
    public void AggiuntaMeseRiferimento_BuildTargetModel_ContieneAnnoEMese()
    {
        IModel model = BuildTargetModel(new AggiuntaMeseRiferimento());

        IEntityType? fatturaLuce =
            model.FindEntityType(
                "GestioneSpese.Domain.Entities.FatturaLuce");

        Assert.NotNull(fatturaLuce);

        IProperty? anno = fatturaLuce.FindProperty("Anno");
        Assert.NotNull(anno);
        Assert.Equal(typeof(int), anno.ClrType);
        Assert.Equal("int", anno.GetColumnType());

        IProperty? mese = fatturaLuce.FindProperty("Mese");
        Assert.NotNull(mese);
        Assert.Equal(typeof(int), mese.ClrType);
        Assert.Equal("int", mese.GetColumnType());

        IIndex? index = fatturaLuce
            .GetIndexes()
            .SingleOrDefault(i =>
                i.Properties.Select(p => p.Name)
                    .SequenceEqual(["Anno", "Mese"]));

        Assert.NotNull(index);
        Assert.True(index.IsUnique);

        ICheckConstraint? checkConstraint = fatturaLuce
            .GetCheckConstraints()
            .SingleOrDefault(c =>
                c.Name == "CK_FattureLuce_Mese");

        Assert.NotNull(checkConstraint);
        Assert.Equal(
            "[Mese] BETWEEN 1 AND 12",
            checkConstraint.Sql);
    }
/// <summary>
/// Verifica che la migration sostituisca MeseRiferimento
/// con le colonne Anno e Mese, creando l'indice univoco
/// e il vincolo sul valore del mese.
/// </summary>
[Fact]
public void AggiuntaMeseRiferimento_Up_ModificaStrutturaMeseRiferimento()
{
    IReadOnlyList<MigrationOperation> operations =
        InvokeUp(new AggiuntaMeseRiferimento());

    Assert.Equal(6, operations.Count);

    Assert.Contains(
        operations,
        operation =>
            operation is DropIndexOperation dropIndex &&
            dropIndex.Table == "FatturaLuce" &&
            dropIndex.Name == "IX_FatturaLuce_MeseRiferimento");

    Assert.Contains(
        operations,
        operation =>
            operation is DropColumnOperation dropColumn &&
            dropColumn.Table == "FatturaLuce" &&
            dropColumn.Name == "MeseRiferimento");

    AddColumnOperation anno = Assert.Single(
        operations.OfType<AddColumnOperation>(),
        operation => operation.Name == "Anno");

    Assert.Equal("FatturaLuce", anno.Table);
    Assert.Equal(typeof(int), anno.ClrType);
    Assert.False(anno.IsNullable);
    Assert.Equal(0, anno.DefaultValue);

    AddColumnOperation mese = Assert.Single(
        operations.OfType<AddColumnOperation>(),
        operation => operation.Name == "Mese");

    Assert.Equal("FatturaLuce", mese.Table);
    Assert.Equal(typeof(int), mese.ClrType);
    Assert.False(mese.IsNullable);
    Assert.Equal(0, mese.DefaultValue);

    CreateIndexOperation index = Assert.Single(
        operations.OfType<CreateIndexOperation>());

    Assert.Equal("FatturaLuce", index.Table);
    Assert.Equal("IX_FatturaLuce_Anno_Mese", index.Name);
    Assert.Equal(["Anno", "Mese"], index.Columns);
    Assert.True(index.IsUnique);

    AddCheckConstraintOperation check = Assert.Single(
        operations.OfType<AddCheckConstraintOperation>());

    Assert.Equal("FatturaLuce", check.Table);
    Assert.Equal("CK_FattureLuce_Mese", check.Name);
    Assert.Equal("[Mese] BETWEEN 1 AND 12", check.Sql);
}

/// <summary>
/// Verifica che il rollback ripristini MeseRiferimento
/// come colonna calcolata, il relativo indice univoco
/// e rimuova Anno, Mese e il vincolo.
/// </summary>
[Fact]
public void AggiuntaMeseRiferimento_Down_RipristinaMeseRiferimento()
{
    IReadOnlyList<MigrationOperation> operations =
        InvokeDown(new AggiuntaMeseRiferimento());

    Assert.Equal(6, operations.Count);

    Assert.Contains(
        operations,
        operation =>
            operation is DropIndexOperation dropIndex &&
            dropIndex.Table == "FatturaLuce" &&
            dropIndex.Name == "IX_FatturaLuce_Anno_Mese");

    Assert.Contains(
        operations,
        operation =>
            operation is DropCheckConstraintOperation dropCheck &&
            dropCheck.Table == "FatturaLuce" &&
            dropCheck.Name == "CK_FattureLuce_Mese");

    Assert.Contains(
        operations,
        operation =>
            operation is DropColumnOperation dropColumn &&
            dropColumn.Table == "FatturaLuce" &&
            dropColumn.Name == "Anno");

    Assert.Contains(
        operations,
        operation =>
            operation is DropColumnOperation dropColumn &&
            dropColumn.Table == "FatturaLuce" &&
            dropColumn.Name == "Mese");

    AddColumnOperation column = Assert.Single(
        operations.OfType<AddColumnOperation>());

    Assert.Equal("FatturaLuce", column.Table);
    Assert.Equal("MeseRiferimento", column.Name);
    Assert.Equal(typeof(DateOnly), column.ClrType);
    Assert.False(column.IsNullable);
    Assert.Equal(
        "DATEFROMPARTS(YEAR([DataEmissione]), MONTH([DataEmissione]), 1)",
        column.ComputedColumnSql);
    Assert.True(column.IsStored);

    CreateIndexOperation index = Assert.Single(
        operations.OfType<CreateIndexOperation>());

    Assert.Equal("FatturaLuce", index.Table);
    Assert.Equal("IX_FatturaLuce_MeseRiferimento", index.Name);
    Assert.Equal(["MeseRiferimento"], index.Columns);
    Assert.True(index.IsUnique);
}

#endregion

    #region MeseRiferimentoUnico
    /// <summary>
    /// Verifica che il modello generato dalla migration contenga
    /// MeseRiferimento come char(7), l'indice univoco e il vincolo
    /// sul formato del mese di riferimento.
    /// </summary>
    [Fact]
    public void MeseRiferimentoUnico_BuildTargetModel_ContieneMeseRiferimento()
    {
        IModel model = BuildTargetModel(new MeseRiferimentoUnico());

        IEntityType? fatturaLuce =
            model.FindEntityType(
                "GestioneSpese.Domain.Entities.FatturaLuce");

        Assert.NotNull(fatturaLuce);

        IProperty? meseRiferimento =
            fatturaLuce.FindProperty("MeseRiferimento");

        Assert.NotNull(meseRiferimento);
        Assert.Equal(typeof(string), meseRiferimento.ClrType);
        Assert.Equal("char(7)", meseRiferimento.GetColumnType());
        Assert.Equal(7, meseRiferimento.GetMaxLength());
        Assert.False(meseRiferimento.IsUnicode());
        Assert.True(meseRiferimento.IsFixedLength());
        Assert.False(meseRiferimento.IsNullable);

        IIndex? index = fatturaLuce
            .GetIndexes()
            .SingleOrDefault(i =>
                i.Properties.Select(p => p.Name)
                    .SequenceEqual(["MeseRiferimento"]));

        Assert.NotNull(index);
        Assert.True(index.IsUnique);

        ICheckConstraint? checkConstraint = fatturaLuce
            .GetCheckConstraints()
            .SingleOrDefault(c =>
                c.Name == "CK_FattureLuce_MeseRiferimento");

        Assert.NotNull(checkConstraint);
        Assert.Equal(
            "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/0[1-9]' OR " +
            "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/1[0-2]'",
            checkConstraint.Sql);
    }
/// <summary>
/// Verifica che la migration sostituisca Anno e Mese con
/// MeseRiferimento, creando l'indice univoco e il vincolo
/// sul formato AAAA/MM.
/// </summary>
[Fact]
public void MeseRiferimentoUnico_Up_SostituisceAnnoEMeseConMeseRiferimento()
{
    IReadOnlyList<MigrationOperation> operations =
        InvokeUp(new MeseRiferimentoUnico());

    Assert.Equal(7, operations.Count);

    Assert.Contains(
        operations,
        operation =>
            operation is DropIndexOperation dropIndex &&
            dropIndex.Table == "FatturaLuce" &&
            dropIndex.Name == "IX_FatturaLuce_Anno_Mese");

    Assert.Contains(
        operations,
        operation =>
            operation is DropCheckConstraintOperation dropCheck &&
            dropCheck.Table == "FatturaLuce" &&
            dropCheck.Name == "CK_FattureLuce_Mese");

    Assert.Contains(
        operations,
        operation =>
            operation is DropColumnOperation dropColumn &&
            dropColumn.Table == "FatturaLuce" &&
            dropColumn.Name == "Anno");

    Assert.Contains(
        operations,
        operation =>
            operation is DropColumnOperation dropColumn &&
            dropColumn.Table == "FatturaLuce" &&
            dropColumn.Name == "Mese");

    AddColumnOperation column = Assert.Single(
        operations.OfType<AddColumnOperation>());

    Assert.Equal("FatturaLuce", column.Table);
    Assert.Equal("MeseRiferimento", column.Name);
    Assert.Equal(typeof(string), column.ClrType);
    Assert.Equal("char(7)", column.ColumnType);
    Assert.False(column.IsNullable);
    Assert.False(column.IsUnicode);
    Assert.True(column.IsFixedLength);
    Assert.Equal(7, column.MaxLength);
    Assert.Equal(string.Empty, column.DefaultValue);

    CreateIndexOperation index = Assert.Single(
        operations.OfType<CreateIndexOperation>());

    Assert.Equal("FatturaLuce", index.Table);
    Assert.Equal("IX_FatturaLuce_MeseRiferimento", index.Name);
    Assert.Equal(["MeseRiferimento"], index.Columns);
    Assert.True(index.IsUnique);

    AddCheckConstraintOperation check = Assert.Single(
        operations.OfType<AddCheckConstraintOperation>());

    Assert.Equal("FatturaLuce", check.Table);
    Assert.Equal("CK_FattureLuce_MeseRiferimento", check.Name);
    Assert.Equal(
        "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/0[1-9]' OR [MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/1[0-2]'",
        check.Sql);
}

/// <summary>
/// Verifica che il rollback della migration ripristini
/// le colonne Anno e Mese, il relativo indice univoco
/// e il vincolo sul mese.
/// </summary>
[Fact]
public void MeseRiferimentoUnico_Down_RipristinaAnnoEMese()
{
    IReadOnlyList<MigrationOperation> operations =
        InvokeDown(new MeseRiferimentoUnico());

    Assert.Equal(7, operations.Count);

    Assert.Contains(
        operations,
        operation =>
            operation is DropIndexOperation dropIndex &&
            dropIndex.Table == "FatturaLuce" &&
            dropIndex.Name == "IX_FatturaLuce_MeseRiferimento");

    Assert.Contains(
        operations,
        operation =>
            operation is DropCheckConstraintOperation dropCheck &&
            dropCheck.Table == "FatturaLuce" &&
            dropCheck.Name == "CK_FattureLuce_MeseRiferimento");

    Assert.Contains(
        operations,
        operation =>
            operation is DropColumnOperation dropColumn &&
            dropColumn.Table == "FatturaLuce" &&
            dropColumn.Name == "MeseRiferimento");

    AddColumnOperation anno = Assert.Single(
        operations.OfType<AddColumnOperation>(),
        operation => operation.Name == "Anno");

    Assert.Equal("FatturaLuce", anno.Table);
    Assert.Equal(typeof(int), anno.ClrType);
    Assert.Equal("int", anno.ColumnType);
    Assert.False(anno.IsNullable);
    Assert.Equal(0, anno.DefaultValue);

    AddColumnOperation mese = Assert.Single(
        operations.OfType<AddColumnOperation>(),
        operation => operation.Name == "Mese");

    Assert.Equal("FatturaLuce", mese.Table);
    Assert.Equal(typeof(int), mese.ClrType);
    Assert.Equal("int", mese.ColumnType);
    Assert.False(mese.IsNullable);
    Assert.Equal(0, mese.DefaultValue);

    CreateIndexOperation index = Assert.Single(
        operations.OfType<CreateIndexOperation>());

    Assert.Equal("FatturaLuce", index.Table);
    Assert.Equal("IX_FatturaLuce_Anno_Mese", index.Name);
    Assert.Equal(["Anno", "Mese"], index.Columns);
    Assert.True(index.IsUnique);

    AddCheckConstraintOperation check = Assert.Single(
        operations.OfType<AddCheckConstraintOperation>());

    Assert.Equal("FatturaLuce", check.Table);
    Assert.Equal("CK_FattureLuce_Mese", check.Name);
    Assert.Equal("[Mese] BETWEEN 1 AND 12", check.Sql);
}

#endregion
}