const mysql = require("mysql2/promise");
const fs = require("fs");

const config = {
    host: process.env.DB_HOST || "127.0.0.1",
    port: Number(process.env.DB_PORT || 3307),
    user: process.env.DB_USER || "root",
    password: process.env.DB_PASSWORD || "",
    database: process.env.DB_NAME || "petlimeira"
};

async function main() {
    const connection = await mysql.createConnection(config);

    console.log(`Conectado em ${config.database}`);

    // Descobre as tabelas.
    const [tables] = await connection.query(`
        SELECT TABLE_NAME
        FROM information_schema.TABLES
        WHERE TABLE_SCHEMA = ?
          AND TABLE_TYPE = 'BASE TABLE'
        ORDER BY TABLE_NAME
    `, [config.database]);

    const resultado = {
        database: config.database,
        generatedAt: new Date().toISOString(),
        tables: {}
    };

    for (const table of tables) {
        const nomeTabela = table.TABLE_NAME;

        console.log(`Lendo tabela: ${nomeTabela}`);

        // Estrutura das colunas.
        const [columns] = await connection.query(`
            SELECT
                COLUMN_NAME,
                COLUMN_TYPE,
                IS_NULLABLE,
                COLUMN_DEFAULT,
                EXTRA,
                COLUMN_KEY
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = ?
              AND TABLE_NAME = ?
            ORDER BY ORDINAL_POSITION
        `, [config.database, nomeTabela]);

        const estrutura = {};

        for (const col of columns) {
            estrutura[col.COLUMN_NAME] = {
                type: col.COLUMN_TYPE,
                nullable: col.IS_NULLABLE === "YES",
                default: col.COLUMN_DEFAULT,
                autoIncrement: col.EXTRA.includes("auto_increment"),
                primaryKey: col.COLUMN_KEY === "PRI",
                unique: col.COLUMN_KEY === "UNI"
            };
        }

        // Foreign keys.
        const [foreignKeys] = await connection.query(`
            SELECT
                COLUMN_NAME,
                REFERENCED_TABLE_NAME,
                REFERENCED_COLUMN_NAME,
                CONSTRAINT_NAME
            FROM information_schema.KEY_COLUMN_USAGE
            WHERE TABLE_SCHEMA = ?
              AND TABLE_NAME = ?
              AND REFERENCED_TABLE_NAME IS NOT NULL
        `, [config.database, nomeTabela]);

        for (const fk of foreignKeys) {
            if (!estrutura[fk.COLUMN_NAME].foreignKeys) {
                estrutura[fk.COLUMN_NAME].foreignKeys = [];
            }

            estrutura[fk.COLUMN_NAME].foreignKeys.push({
                table: fk.REFERENCED_TABLE_NAME,
                column: fk.REFERENCED_COLUMN_NAME,
                constraint: fk.CONSTRAINT_NAME
            });
        }

        // Dados.
        const [rows] = await connection.query(
            `SELECT * FROM \`${nomeTabela.replace(/`/g, "``")}\``
        );

        resultado.tables[nomeTabela] = {
            columns: estrutura,
            rowCount: rows.length,
            rows
        };
    }

    await connection.end();

    fs.writeFileSync(
        "petlimeira-reverso.json",
        JSON.stringify(resultado, null, 2),
        "utf8"
    );

    console.log("");
    console.log("Extração concluída.");
    console.log("Arquivo: petlimeira-reverso.json");
}

main().catch(error => {
    console.error("Erro:", error.message);
    process.exit(1);
});