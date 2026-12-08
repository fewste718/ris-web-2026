using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

public partial class DemoUserPasswords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Обновляет только первоначальные учебные хеши в ранее созданных базах.
        migrationBuilder.Sql("""
            UPDATE users SET password_hash = 'AQAAAAIAAYagAAAAEN1XHvHfeLR/CvM4gt4xOSGZdD/PTlkrf+DENnFw0ME0PwYU/49gNFgYpEiHY1o4Vg=='
            WHERE id = 1 AND login = 'dispatcher1'
                AND password_hash = 'AQAAAAIAAYagAAAAED3dul177ZRdcM8wAY6JtCPPMYLXttLpfDYgmWPcSlXBDhwxYzIqrgSm3U0OxTEpZg==';
            UPDATE users SET password_hash = 'AQAAAAIAAYagAAAAEG+oQQiyvY0yNwPyyZQ6tX4ZGn7dtZipnqC5Ae26AL0u1hKeGjkh9YllT0BheZZWew=='
            WHERE id = 2 AND login = 'engineer1'
                AND password_hash = 'AQAAAAIAAYagAAAAEJ5xGucLBig6fYmt3HmipYZUmBZ/8ijoami07slzi6oS14898dubiWVvl8kbD9E/XQ==';
            UPDATE users SET password_hash = 'AQAAAAIAAYagAAAAEBSoxAMxx8AI9sdz8fZqswutM4jyH0x/4F3YavGfT7w9H0mjE9qpG5syTPZCTe06LA=='
            WHERE id = 3 AND login = 'engineer2'
                AND password_hash = 'AQAAAAIAAYagAAAAEPegoACPr2Pzpiofk6omGhLgjUdllVW1tUQryLB+6W5geGgFbH0gx/1b0lxNr7NPCg==';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // InitialCreate теперь тоже содержит рабочие хеши.
    }
}
