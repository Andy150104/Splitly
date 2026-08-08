using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Services;
using BillSplitService.Application.Features.Authentication.Logout;
using BillSplitService.Application.Features.Authentication.RefreshSession;
using BillSplitService.Application.Features.Authentication.GoogleLogin;
using BillSplitService.Application.Features.Authentication.DevLogin;
using BillSplitService.Application.Features.Bills.AddBillMembers;
using BillSplitService.Application.Features.Bills.CalculateBill;
using BillSplitService.Application.Features.Bills.CancelBill;
using BillSplitService.Application.Features.Bills.CreateBill;
using BillSplitService.Application.Features.Bills.GetBill;
using BillSplitService.Application.Features.Bills.ListBills;
using BillSplitService.Application.Features.Bills.PublishBill;
using BillSplitService.Application.Features.Bills.RemoveBillMember;
using BillSplitService.Application.Features.Bills.SendBillReminders;
using BillSplitService.Application.Features.Bills.UpdateBill;
using BillSplitService.Application.Features.Groups.AddGroupMembers;
using BillSplitService.Application.Features.Groups.CloseGroup;
using BillSplitService.Application.Features.Groups.CreateGroup;
using BillSplitService.Application.Features.Groups.GetGroup;
using BillSplitService.Application.Features.Groups.ListGroups;
using BillSplitService.Application.Features.Groups.RemoveGroupMember;
using BillSplitService.Application.Features.Payments.RecordManualPayment;
using BillSplitService.Application.Features.Administration.ChangeUserAccess;
using BillSplitService.Application.Features.Administration.ListUsers;
using Microsoft.Extensions.DependencyInjection;

namespace BillSplitService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IBillSplitCalculator, EqualBillSplitCalculator>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ISecureTokenService, SecureTokenService>();
        services.AddScoped<GoogleLoginHandler>();
        services.AddScoped<DevLoginHandler>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<CreateGroupHandler>();
        services.AddScoped<AddGroupMembersHandler>();
        services.AddScoped<ListGroupsHandler>();
        services.AddScoped<GetGroupHandler>();
        services.AddScoped<RemoveGroupMemberHandler>();
        services.AddScoped<CloseGroupHandler>();
        services.AddScoped<CreateBillHandler>();
        services.AddScoped<UpdateBillHandler>();
        services.AddScoped<AddBillMembersHandler>();
        services.AddScoped<RemoveBillMemberHandler>();
        services.AddScoped<CalculateBillHandler>();
        services.AddScoped<PublishBillHandler>();
        services.AddScoped<ListBillsHandler>();
        services.AddScoped<GetBillHandler>();
        services.AddScoped<CancelBillHandler>();
        services.AddScoped<SendBillRemindersHandler>();
        services.AddScoped<RecordManualPaymentHandler>();
        services.AddScoped<ListUsersHandler>();
        services.AddScoped<ChangeUserAccessHandler>();
        return services;
    }
}
