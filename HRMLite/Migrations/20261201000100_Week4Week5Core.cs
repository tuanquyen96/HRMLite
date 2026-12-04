using HRMLite.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRMLite.Migrations;

public partial class Week4Week5Core : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "SoNgayPhepNam", table: "NhanViens", type: "int", nullable: false, defaultValue: 12);
        migrationBuilder.AddColumn<int>(
            name: "SoNgayPhepDaDung", table: "NhanViens", type: "int", nullable: false, defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "LaDotXuat", table: "NghiPheps", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<DateTime>(
            name: "NgayTao", table: "NghiPheps", type: "datetime2", nullable: false, defaultValueSql: "GETDATE()");
        migrationBuilder.AddColumn<string>(
            name: "LyDoTuChoi", table: "NghiPheps", type: "nvarchar(500)", maxLength: 500, nullable: true);
        migrationBuilder.AddColumn<int>(
            name: "SoNgayNghi", table: "NghiPheps", type: "int", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<decimal>(
            name: "SoGioOT", table: "NghiPheps", type: "decimal(8,2)", nullable: false, defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "SoGioOT", table: "ChiTietChamCongs", type: "decimal(8,2)", nullable: false, defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "OTAmount", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(
            name: "BHXH", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(
            name: "BHYT", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(
            name: "ThueTNCN", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);

        migrationBuilder.CreateIndex(
            name: "IX_LichLamViecs_NhanVienId_NgayLam",
            table: "LichLamViecs",
            columns: new[] { "NhanVienId", "NgayLam" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_LichLamViecs_NhanVienId_NgayLam", table: "LichLamViecs");
        migrationBuilder.DropColumn(name: "SoNgayPhepNam", table: "NhanViens");
        migrationBuilder.DropColumn(name: "SoNgayPhepDaDung", table: "NhanViens");
        migrationBuilder.DropColumn(name: "LaDotXuat", table: "NghiPheps");
        migrationBuilder.DropColumn(name: "NgayTao", table: "NghiPheps");
        migrationBuilder.DropColumn(name: "LyDoTuChoi", table: "NghiPheps");
        migrationBuilder.DropColumn(name: "SoNgayNghi", table: "NghiPheps");
        migrationBuilder.DropColumn(name: "SoGioOT", table: "NghiPheps");
        migrationBuilder.DropColumn(name: "SoGioOT", table: "ChiTietChamCongs");
        migrationBuilder.DropColumn(name: "OTAmount", table: "ChiTietBangLuongs");
        migrationBuilder.DropColumn(name: "BHXH", table: "ChiTietBangLuongs");
        migrationBuilder.DropColumn(name: "BHYT", table: "ChiTietBangLuongs");
        migrationBuilder.DropColumn(name: "ThueTNCN", table: "ChiTietBangLuongs");
    }
}
