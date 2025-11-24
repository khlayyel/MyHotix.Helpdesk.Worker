using MyHotix.Helpdesk.Domain.Entities;
using MyHotix.Helpdesk.Domain.Models;

namespace MyHotix.Helpdesk.Domain.Interfaces;

public interface IEmailParser
{
    EmailData Parse(EmailEnvelope envelope);
}



