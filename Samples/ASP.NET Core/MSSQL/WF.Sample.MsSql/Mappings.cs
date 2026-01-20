using AutoMapper;
using System;
using WF.Sample.MsSql.Entities;

namespace WF.Sample.MsSql
{
    internal static class Mappings
    {
        public static IMapper Mapper { get { return _mapper.Value; } }

        private static Lazy<IMapper> _mapper = new Lazy<IMapper>(GetMapper);

        private static IMapper GetMapper()
        {
            var config = new MapperConfiguration(cfg => {

                cfg.CreateMap<StructDivision, Business.Model.StructDivision>();
                cfg.CreateMap<Employee, Business.Model.Employee>();
                cfg.CreateMap<Role, Business.Model.Role>();
                cfg.CreateMap<EmployeeRole, Business.Model.EmployeeRole>();
                cfg.CreateMap<TenantWorkflowScheme, Business.Model.TenantWorkflowSchemeModel>()
                    .ForMember(dest => dest.Name, opt =>
                    {
                        opt.MapFrom(src => src.Tenant.TenantName);
                    });

                cfg.CreateMap<Document, Business.Model.Document>();
            });

            var mapper = config.CreateMapper();

            return mapper;
        }
    }
}
