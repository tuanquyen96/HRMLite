using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRMLite.Migrations;

public partial class AddWorkMetricsAndPositionAllowance : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(name: "PhuCapChucVu", table: "ChucVus", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<int>(name: "PhutDiTre", table: "ChiTietChamCongs", type: "int", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "PhutVeSom", table: "ChiTietChamCongs", type: "int", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<decimal>(name: "CongThucTe", table: "ChiTietChamCongs", type: "decimal(4,2)", nullable: false, defaultValue: 0m);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PhuCapChucVu", table: "ChucVus");
        migrationBuilder.DropColumn(name: "PhutDiTre", table: "ChiTietChamCongs");
        migrationBuilder.DropColumn(name: "PhutVeSom", table: "ChiTietChamCongs");
        migrationBuilder.DropColumn(name: "CongThucTe", table: "ChiTietChamCongs");
    }
}
