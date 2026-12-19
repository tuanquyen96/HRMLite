using HRMLite.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRMLite.Migrations;

public partial class HRMReportAlignment : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "ThoiGianNghi", table: "CaLamViecs", type: "int", nullable: false, defaultValue: 60);

        migrationBuilder.AddColumn<decimal>(name: "MucLuongDongBaoHiem", table: "HopDongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "PhuCapAnTrua", table: "HopDongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<bool>(name: "IsActive", table: "HopDongs", type: "bit", nullable: false, defaultValue: true);

        migrationBuilder.AddColumn<int>(name: "SoNgayCongChuan", table: "BangLuongs", type: "int", nullable: false, defaultValue: 22);
        migrationBuilder.AddColumn<DateTime>(name: "NgayChot", table: "BangLuongs", type: "datetime2", nullable: true);

        migrationBuilder.AddColumn<decimal>(name: "Thuong", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "KhauTruBoSung", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "BHTN", table: "ChiTietBangLuongs", type: "decimal(18,2)", nullable: false, defaultValue: 0m);

        migrationBuilder.AddColumn<DateTime>(name: "GioVaoDeXuat", table: "NghiPheps", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "GioRaDeXuat", table: "NghiPheps", type: "datetime2", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ThoiGianNghi", table: "CaLamViecs");
        migrationBuilder.DropColumn(name: "MucLuongDongBaoHiem", table: "HopDongs");
        migrationBuilder.DropColumn(name: "PhuCapAnTrua", table: "HopDongs");
        migrationBuilder.DropColumn(name: "IsActive", table: "HopDongs");
        migrationBuilder.DropColumn(name: "SoNgayCongChuan", table: "BangLuongs");
        migrationBuilder.DropColumn(name: "NgayChot", table: "BangLuongs");
        migrationBuilder.DropColumn(name: "Thuong", table: "ChiTietBangLuongs");
        migrationBuilder.DropColumn(name: "KhauTruBoSung", table: "ChiTietBangLuongs");
        migrationBuilder.DropColumn(name: "BHTN", table: "ChiTietBangLuongs");
        migrationBuilder.DropColumn(name: "GioVaoDeXuat", table: "NghiPheps");
        migrationBuilder.DropColumn(name: "GioRaDeXuat", table: "NghiPheps");
    }
}
