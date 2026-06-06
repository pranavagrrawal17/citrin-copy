using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Citrine.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_Employees_EmployeeId",
                schema: "citrine",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeLeaveBalances_Employees_EmployeeId",
                schema: "citrine",
                table: "EmployeeLeaveBalances");

            migrationBuilder.DropForeignKey(
                name: "FK_Employees_Departments_DepartmentId",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropForeignKey(
                name: "FK_LeaveRequests_Employees_EmployeeId",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_LocationLogs_Employees_EmployeeId",
                schema: "citrine",
                table: "LocationLogs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_LeaveRequests",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Employees",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_Employees_DepartmentId",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_Employees_Email",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EmployeeLeaveBalances",
                schema: "citrine",
                table: "EmployeeLeaveBalances");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeLeaveBalances_EmployeeId",
                schema: "citrine",
                table: "EmployeeLeaveBalances");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Departments",
                schema: "citrine",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "IsIdle",
                schema: "citrine",
                table: "LocationLogs");

            migrationBuilder.DropColumn(
                name: "Provider",
                schema: "citrine",
                table: "LocationLogs");

            migrationBuilder.DropColumn(
                name: "Speed",
                schema: "citrine",
                table: "LocationLogs");

            migrationBuilder.DropColumn(
                name: "ApprovedById",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "EndDate",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "LeaveType",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "StartDate",
                schema: "citrine",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                schema: "citrine",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "citrine",
                table: "EmployeeLeaveBalances");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                schema: "citrine",
                table: "EmployeeLeaveBalances");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "citrine",
                table: "EmployeeLeaveBalances");

            migrationBuilder.DropColumn(
                name: "Code",
                schema: "citrine",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "citrine",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "citrine",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "Name",
                schema: "citrine",
                table: "Departments");

            migrationBuilder.RenameTable(
                name: "LocationLogs",
                schema: "citrine",
                newName: "LocationLogs");

            migrationBuilder.RenameTable(
                name: "AuditLogs",
                schema: "citrine",
                newName: "AuditLogs");

            migrationBuilder.RenameTable(
                name: "AttendanceRecords",
                schema: "citrine",
                newName: "AttendanceRecords");

            migrationBuilder.RenameTable(
                name: "LeaveRequests",
                schema: "citrine",
                newName: "tblLeaves");

            migrationBuilder.RenameTable(
                name: "Employees",
                schema: "citrine",
                newName: "tblUsersRegistration");

            migrationBuilder.RenameTable(
                name: "EmployeeLeaveBalances",
                schema: "citrine",
                newName: "tblLeaveBalance");

            migrationBuilder.RenameTable(
                name: "Departments",
                schema: "citrine",
                newName: "tblBranches");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "tblLeaves",
                newName: "LeaveTypeId");

            migrationBuilder.RenameColumn(
                name: "RejectionReason",
                table: "tblLeaves",
                newName: "Remarks");

            migrationBuilder.RenameColumn(
                name: "ModifiedBy",
                table: "tblLeaves",
                newName: "ReasonOfLeave");

            migrationBuilder.RenameColumn(
                name: "ModifiedAt",
                table: "tblLeaves",
                newName: "ToDate");

            migrationBuilder.RenameColumn(
                name: "ManagerApprovedById",
                table: "tblLeaves",
                newName: "TotalDays");

            migrationBuilder.RenameColumn(
                name: "HRApprovedById",
                table: "tblLeaves",
                newName: "ApprovedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "tblLeaves",
                newName: "LeaveStatus");

            migrationBuilder.RenameColumn(
                name: "AttachmentPath",
                table: "tblLeaves",
                newName: "Documents");

            migrationBuilder.RenameColumn(
                name: "ActionedAt",
                table: "tblLeaves",
                newName: "FromDate");

            migrationBuilder.RenameIndex(
                name: "IX_LeaveRequests_EmployeeId",
                table: "tblLeaves",
                newName: "IX_tblLeaves_EmployeeId");

            migrationBuilder.RenameColumn(
                name: "Address2",
                table: "tblUsersRegistration",
                newName: "address2");

            migrationBuilder.RenameColumn(
                name: "Address1",
                table: "tblUsersRegistration",
                newName: "address1");

            migrationBuilder.RenameColumn(
                name: "Role",
                table: "tblUsersRegistration",
                newName: "WorkLocation");

            migrationBuilder.RenameColumn(
                name: "ProfilePictureUrl",
                table: "tblUsersRegistration",
                newName: "Username");

            migrationBuilder.RenameColumn(
                name: "ModifiedBy",
                table: "tblUsersRegistration",
                newName: "ProfileImagePath");

            migrationBuilder.RenameColumn(
                name: "ModifiedAt",
                table: "tblUsersRegistration",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "DepartmentId",
                table: "tblUsersRegistration",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "tblUsersRegistration",
                newName: "UsersRegistrationId");

            migrationBuilder.RenameColumn(
                name: "SickLeavesRemaining",
                table: "tblLeaveBalance",
                newName: "UsedLeaves");

            migrationBuilder.RenameColumn(
                name: "ModifiedBy",
                table: "tblLeaveBalance",
                newName: "QuarterName");

            migrationBuilder.RenameColumn(
                name: "ModifiedAt",
                table: "tblLeaveBalance",
                newName: "LastCreditDate");

            migrationBuilder.RenameColumn(
                name: "CasualLeavesRemaining",
                table: "tblLeaveBalance",
                newName: "TotalLeaves");

            migrationBuilder.RenameColumn(
                name: "AnnualLeavesRemaining",
                table: "tblLeaveBalance",
                newName: "RemainingLeaves");

            migrationBuilder.RenameColumn(
                name: "ModifiedBy",
                table: "tblBranches",
                newName: "UcsNo");

            migrationBuilder.RenameColumn(
                name: "ModifiedAt",
                table: "tblBranches",
                newName: "EditedDate");

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "tblLeaves",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "AppliedDate",
                table: "tblLeaves",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "tblUsersRegistration",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "tblUsersRegistration",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "tblUsersRegistration",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "tblUsersRegistration",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "tblUsersRegistration",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Password",
                table: "tblUsersRegistration",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiryDate",
                table: "tblLeaveBalance",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LeaveTypeId",
                table: "tblLeaveBalance",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "tblBranches",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchHeadContact",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchHeadName",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "tblBranches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "tblBranches",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "District",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EditedBy",
                table: "tblBranches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Group",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "tblBranches",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phase",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Regional",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "tblBranches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_tblLeaves",
                table: "tblLeaves",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tblUsersRegistration",
                table: "tblUsersRegistration",
                column: "UsersRegistrationId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tblLeaveBalance",
                table: "tblLeaveBalance",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tblBranches",
                table: "tblBranches",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tblHolidays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HolidayDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsRecurring = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tblHolidays", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tblUsersRegistration_BranchId",
                table: "tblUsersRegistration",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_tblUsersRegistration_RoleId",
                table: "tblUsersRegistration",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_tblLeaveBalance_EmployeeId",
                table: "tblLeaveBalance",
                column: "EmployeeId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_tblUsersRegistration_EmployeeId",
                table: "AttendanceRecords",
                column: "EmployeeId",
                principalTable: "tblUsersRegistration",
                principalColumn: "UsersRegistrationId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LocationLogs_tblUsersRegistration_EmployeeId",
                table: "LocationLogs",
                column: "EmployeeId",
                principalTable: "tblUsersRegistration",
                principalColumn: "UsersRegistrationId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_tblLeaveBalance_tblUsersRegistration_EmployeeId",
                table: "tblLeaveBalance",
                column: "EmployeeId",
                principalTable: "tblUsersRegistration",
                principalColumn: "UsersRegistrationId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_tblLeaves_tblUsersRegistration_EmployeeId",
                table: "tblLeaves",
                column: "EmployeeId",
                principalTable: "tblUsersRegistration",
                principalColumn: "UsersRegistrationId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_tblUsersRegistration_Roles_RoleId",
                table: "tblUsersRegistration",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_tblUsersRegistration_tblBranches_BranchId",
                table: "tblUsersRegistration",
                column: "BranchId",
                principalTable: "tblBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_tblUsersRegistration_EmployeeId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_LocationLogs_tblUsersRegistration_EmployeeId",
                table: "LocationLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_tblLeaveBalance_tblUsersRegistration_EmployeeId",
                table: "tblLeaveBalance");

            migrationBuilder.DropForeignKey(
                name: "FK_tblLeaves_tblUsersRegistration_EmployeeId",
                table: "tblLeaves");

            migrationBuilder.DropForeignKey(
                name: "FK_tblUsersRegistration_Roles_RoleId",
                table: "tblUsersRegistration");

            migrationBuilder.DropForeignKey(
                name: "FK_tblUsersRegistration_tblBranches_BranchId",
                table: "tblUsersRegistration");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "tblHolidays");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tblUsersRegistration",
                table: "tblUsersRegistration");

            migrationBuilder.DropIndex(
                name: "IX_tblUsersRegistration_BranchId",
                table: "tblUsersRegistration");

            migrationBuilder.DropIndex(
                name: "IX_tblUsersRegistration_RoleId",
                table: "tblUsersRegistration");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tblLeaves",
                table: "tblLeaves");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tblLeaveBalance",
                table: "tblLeaveBalance");

            migrationBuilder.DropIndex(
                name: "IX_tblLeaveBalance_EmployeeId",
                table: "tblLeaveBalance");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tblBranches",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "tblUsersRegistration");

            migrationBuilder.DropColumn(
                name: "Password",
                table: "tblUsersRegistration");

            migrationBuilder.DropColumn(
                name: "AppliedDate",
                table: "tblLeaves");

            migrationBuilder.DropColumn(
                name: "ExpiryDate",
                table: "tblLeaveBalance");

            migrationBuilder.DropColumn(
                name: "LeaveTypeId",
                table: "tblLeaveBalance");

            migrationBuilder.DropColumn(
                name: "BranchHeadContact",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "BranchHeadName",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "District",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "EditedBy",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "Group",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "Location",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "Phase",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "Regional",
                table: "tblBranches");

            migrationBuilder.DropColumn(
                name: "State",
                table: "tblBranches");

            migrationBuilder.EnsureSchema(
                name: "citrine");

            migrationBuilder.RenameTable(
                name: "LocationLogs",
                newName: "LocationLogs",
                newSchema: "citrine");

            migrationBuilder.RenameTable(
                name: "AuditLogs",
                newName: "AuditLogs",
                newSchema: "citrine");

            migrationBuilder.RenameTable(
                name: "AttendanceRecords",
                newName: "AttendanceRecords",
                newSchema: "citrine");

            migrationBuilder.RenameTable(
                name: "tblUsersRegistration",
                newName: "Employees",
                newSchema: "citrine");

            migrationBuilder.RenameTable(
                name: "tblLeaves",
                newName: "LeaveRequests",
                newSchema: "citrine");

            migrationBuilder.RenameTable(
                name: "tblLeaveBalance",
                newName: "EmployeeLeaveBalances",
                newSchema: "citrine");

            migrationBuilder.RenameTable(
                name: "tblBranches",
                newName: "Departments",
                newSchema: "citrine");

            migrationBuilder.RenameColumn(
                name: "address2",
                schema: "citrine",
                table: "Employees",
                newName: "Address2");

            migrationBuilder.RenameColumn(
                name: "address1",
                schema: "citrine",
                table: "Employees",
                newName: "Address1");

            migrationBuilder.RenameColumn(
                name: "WorkLocation",
                schema: "citrine",
                table: "Employees",
                newName: "Role");

            migrationBuilder.RenameColumn(
                name: "Username",
                schema: "citrine",
                table: "Employees",
                newName: "ProfilePictureUrl");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                schema: "citrine",
                table: "Employees",
                newName: "ModifiedAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                schema: "citrine",
                table: "Employees",
                newName: "DepartmentId");

            migrationBuilder.RenameColumn(
                name: "ProfileImagePath",
                schema: "citrine",
                table: "Employees",
                newName: "ModifiedBy");

            migrationBuilder.RenameColumn(
                name: "UsersRegistrationId",
                schema: "citrine",
                table: "Employees",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "TotalDays",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "ManagerApprovedById");

            migrationBuilder.RenameColumn(
                name: "ToDate",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "ModifiedAt");

            migrationBuilder.RenameColumn(
                name: "Remarks",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "RejectionReason");

            migrationBuilder.RenameColumn(
                name: "ReasonOfLeave",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "ModifiedBy");

            migrationBuilder.RenameColumn(
                name: "LeaveTypeId",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "LeaveStatus",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "FromDate",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "ActionedAt");

            migrationBuilder.RenameColumn(
                name: "Documents",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "AttachmentPath");

            migrationBuilder.RenameColumn(
                name: "ApprovedBy",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "HRApprovedById");

            migrationBuilder.RenameIndex(
                name: "IX_tblLeaves_EmployeeId",
                schema: "citrine",
                table: "LeaveRequests",
                newName: "IX_LeaveRequests_EmployeeId");

            migrationBuilder.RenameColumn(
                name: "UsedLeaves",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                newName: "SickLeavesRemaining");

            migrationBuilder.RenameColumn(
                name: "TotalLeaves",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                newName: "CasualLeavesRemaining");

            migrationBuilder.RenameColumn(
                name: "RemainingLeaves",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                newName: "AnnualLeavesRemaining");

            migrationBuilder.RenameColumn(
                name: "QuarterName",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                newName: "ModifiedBy");

            migrationBuilder.RenameColumn(
                name: "LastCreditDate",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                newName: "ModifiedAt");

            migrationBuilder.RenameColumn(
                name: "UcsNo",
                schema: "citrine",
                table: "Departments",
                newName: "ModifiedBy");

            migrationBuilder.RenameColumn(
                name: "EditedDate",
                schema: "citrine",
                table: "Departments",
                newName: "ModifiedAt");

            migrationBuilder.AddColumn<bool>(
                name: "IsIdle",
                schema: "citrine",
                table: "LocationLogs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                schema: "citrine",
                table: "LocationLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Speed",
                schema: "citrine",
                table: "LocationLogs",
                type: "float",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "citrine",
                table: "Employees",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                schema: "citrine",
                table: "Employees",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "citrine",
                table: "Employees",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "citrine",
                table: "Employees",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                schema: "citrine",
                table: "Employees",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "citrine",
                table: "Employees",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                schema: "citrine",
                table: "Employees",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                schema: "citrine",
                table: "LeaveRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedById",
                schema: "citrine",
                table: "LeaveRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                schema: "citrine",
                table: "LeaveRequests",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDate",
                schema: "citrine",
                table: "LeaveRequests",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "citrine",
                table: "LeaveRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "LeaveType",
                schema: "citrine",
                table: "LeaveRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartDate",
                schema: "citrine",
                table: "LeaveRequests",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "citrine",
                table: "Departments",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                schema: "citrine",
                table: "Departments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                schema: "citrine",
                table: "Departments",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "citrine",
                table: "Departments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "citrine",
                table: "Departments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Employees",
                schema: "citrine",
                table: "Employees",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_LeaveRequests",
                schema: "citrine",
                table: "LeaveRequests",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EmployeeLeaveBalances",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Departments",
                schema: "citrine",
                table: "Departments",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_DepartmentId",
                schema: "citrine",
                table: "Employees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_Email",
                schema: "citrine",
                table: "Employees",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLeaveBalances_EmployeeId",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                column: "EmployeeId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_Employees_EmployeeId",
                schema: "citrine",
                table: "AttendanceRecords",
                column: "EmployeeId",
                principalSchema: "citrine",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeLeaveBalances_Employees_EmployeeId",
                schema: "citrine",
                table: "EmployeeLeaveBalances",
                column: "EmployeeId",
                principalSchema: "citrine",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Departments_DepartmentId",
                schema: "citrine",
                table: "Employees",
                column: "DepartmentId",
                principalSchema: "citrine",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveRequests_Employees_EmployeeId",
                schema: "citrine",
                table: "LeaveRequests",
                column: "EmployeeId",
                principalSchema: "citrine",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LocationLogs_Employees_EmployeeId",
                schema: "citrine",
                table: "LocationLogs",
                column: "EmployeeId",
                principalSchema: "citrine",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
