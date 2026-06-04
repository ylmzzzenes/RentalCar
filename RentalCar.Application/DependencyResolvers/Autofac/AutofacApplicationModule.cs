using System.Reflection;
using Autofac;
using Autofac.Extras.DynamicProxy;
using Castle.DynamicProxy;
using RentalCar.Application.Services.Cars;
using RentalCar.Core.Interceptors;
using Module = Autofac.Module;

namespace RentalCar.Application.DependencyResolvers.Autofac;

public class AutofacApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        var applicationAssembly = Assembly.GetExecutingAssembly();
        var infrastructureAssembly = Assembly.Load("RentalCar.Infrastructure");

        builder.RegisterType<ListingReliabilityEngine>()
            .AsSelf()
            .InstancePerLifetimeScope();

        builder.RegisterAssemblyTypes(applicationAssembly)
            .AsImplementedInterfaces()
            .EnableInterfaceInterceptors(new ProxyGenerationOptions
            {
                Selector = new AspectInterceptorSelector()
            })
            .InstancePerLifetimeScope();

        builder.RegisterAssemblyTypes(infrastructureAssembly)
            .Where(t => t.Name != "SmtpEmailSender"
                && t.Name != "AIService"
                && t.Name != "AssistantBackedAiService"
                && t.Name != "AiAssistantService"
                && t.Name != "AiIntentResolver"
                && t.Name != "AiAssistantComposer"
                && t.Name != "CarPriceAnalysisService"
                && t.Name != "MarketReferencePriceService"
                && t.Name != "PriceAnalysisNarrativeService"
                && t.Name != "CarPriceAnalysisOrchestrator"
                && t.Name != "EngineScopedPriceAnalysisService"
                && t.Name != "LlmChatCompletionClient"
                && t.Name != "ListingDescriptionAssistantService"
                && t.Name != "CarComparisonNarrativeService")
            .AsImplementedInterfaces()
            .InstancePerLifetimeScope();
    }
}