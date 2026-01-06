## WorkflowEngine.NET

[https://workflowengine.io](https://workflowengine.io)

Email: [support@optimajet.com](mailto:support@optimajet.com)

---

WorkflowEngine.NET - component that adds workflow in your application. It can be fully integrated into your application, or be in the form
of a specific service (such as a web service).

Steps for include the engine into your project: https://workflowengine.io/documentation/how-to-integrate/

### Features

- Process scheme generation in runtime
- Designer of process scheme
- Changing process scheme in runtime is possible
- Pre-execution of process (executing of a process from initial activity to final activity without changing state)
- Simple version control and upgrade of process scheme
- Serialization and saving of parameters on demand
- Support SQL/NoSQL databases

**Workflow Engine NET includes a html5 designer:**
[![Workflow scheme in Designer](./images/scheme.png "Workflow scheme")](https://demo.workflowengine.io/designer)

### Demo

[![Demo](./images/demo.gif "Workflow Engine Demo")](https://www.youtube.com/watch?v=yf6-JY7r7sQ)

### Samples

We have samples with MS SQL, MongoDB, MySQL, Oracle, PostgreSQL. Check out [Samples](Samples).

**Official web site** &mdash; [https://workflowengine.io](https://workflowengine.io)

**Documentation** &mdash; [https://workflowengine.io/documentation](https://workflowengine.io/documentation)

**Designer** &mdash; [https://demo.workflowengine.io/designer](https://demo.workflowengine.io/designer)

**Demo** &mdash; [https://demo.workflowengine.io/](https://demo.workflowengine.io/)

For technical questions, please contact [support@optimajet.com](mailto:support@optimajet.com).

For commercial use, please contact [sales@optimajet.com](mailto:sales@optimajet.com).

**Free limits:**

- Activity: 15
- Transition: 25
- Command: 5
- Schema: 1
- Thread: 1

**Add CEO Rule:**
use workflowenginedb1
GO
 
Insert into [Roles] (Id, Name) values ('7ED52F69-1866-4A80-B6A8-E922F19CA99E', 'CEO')

Insert into Employee values ('B3E478F1-77BA-4E8B-84C5-056363AE258D', 'Chuck', 'F6E34BDF-B769-42DD-A2BE-FEE67FAF9045', 1)

Insert into EmployeeRole values ('B3E478F1-77BA-4E8B-84C5-056363AE258D', '7ED52F69-1866-4A80-B6A8-E922F19CA99E')

**Updated workflow schema that have all poc changes**
Upload xml using file .\SimpleWF-modified.xml