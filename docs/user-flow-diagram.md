# Education Portal user flows

Standalone copy of the [User flows](../README.md#user-flows) section in the README. The diagrams are Mermaid flowcharts: GitHub, GitHub and GitLab draw them directly, and most Markdown viewers do too. The routes are the Angular routes in `src/Web/ClientApp/src/app/app.routes.ts`. The server makes every access decision again, so these diagrams show what each person is offered, not what they are allowed to call.

## 1. Sign-in: which address, then which account

The address picks the school before the login page shows, so each school signs in with its own name, logo and colours. A school without its own domain signs in on the master domain.

```mermaid
flowchart TB
    open(["Open the address"]) --> which{"Which address?"}
    which -- "localhost (master domain)" --> login["/login, master look"]
    which -- "school1.com (own domain)" --> slogin["/login, school's own look<br/>(logo, colours, name)"]
    which -- "school without a domain" --> mlogin["/login on the master domain<br/>with the school's email"]
    which -- "unknown address" --> nf["404, nothing is served"]
    login --> cred{"Email and password correct,<br/>not locked out?"}
    slogin --> cred
    mlogin --> cred
    cred -- "no" --> fail["Same message for every failure<br/>(lockout after repeated tries)"]
    cred -- yes --> otp{"Still on the one-time<br/>password?"}
    otp -- yes --> change["/change-password<br/>choose own password"]
    otp -- no --> role{"Which account?"}
    change --> role
    role -- "master administrator" --> mhome["/schools: every school and its campuses,<br/>plans, invoices, approvals, audit"]
    role -- "school administrator" --> shome["Home: school settings, campuses,<br/>users and roles, subscription"]
    role -- "principal, teacher, other staff" --> thome["Home: only the modules the role allows"]
    role -- "student or parent" --> fhome["Home: own record; parents also<br/>/my-children"]
```

## 2. Getting a school onto the portal

Both forms are on the master domain and create nothing until they are approved (the request form) or create the school at once (the registration form).

```mermaid
flowchart LR
    visitor(["Visitor on the master domain"]) --> reg["/register-school<br/>school name, country, admin email and password"]
    visitor --> req["/request-school<br/>submit a request for a school"]
    reg --> made["School created at once<br/>90-day trial of the Full plan,<br/>administrator signs in on the master domain"]
    req --> pending["Pending request<br/>no account, no domain"]
    pending --> review["Master reviews it on /school-requests"]
    review -- approve --> approved["School created with the domain the<br/>master sets; master adds the first administrator<br/>(one-time password, must change it)"]
    review -- reject --> closed["Request closed"]
```

## 3. Administrator, teacher and staff

A school administrator sets up the school, then gives people accounts and roles. Staff then work inside the modules and campuses their roles allow.

```mermaid
flowchart TB
    sadmin(["School administrator"]) --> settings["Settings: school details, branding,<br/>campus codes"]
    sadmin --> campuses["/campuses and /campuses/new<br/>add campuses"]
    sadmin --> people["/people: add a person and their account,<br/>assign campuses"]
    sadmin --> roles["/roles and /roles/new: rights per module"]
    sadmin --> sub["/subscription: plan, modules,<br/>add-on requests"]
    people --> assign["Give the person roles and campuses"]
    roles --> assign
    assign --> staff(["Teacher or other staff signs in"])
    staff --> menu{"For each menu item:<br/>module on, role right, campus?"}
    menu -- yes --> work["Screen: academics, admissions,<br/>exams, timetable, events, calendar"]
    menu -- no --> hidden["Item not shown; a direct call<br/>still gets 403 from the server"]
```

## 4. Student and parent (several campuses)

Students and parents are read only. A parent sees only their own children, and a person who belongs to several campuses picks one in the app.

```mermaid
flowchart LR
    staffer(["Staff with the Staff module"]) --> add["People: add a student or parent,<br/>with a one-time password"]
    add --> link{"Parent?"}
    link -- yes --> kids["Link the parent to each child<br/>(People, children)"]
    link -- no --> own["Own record only"]
    kids --> login(["Student or parent signs in"])
    own --> login
    login --> camp{"Belongs to several campuses?"}
    camp -- yes --> pick["Campus picked in the app,<br/>carried in the route"]
    camp -- no --> single["Its one campus is used"]
    pick --> view["Read only; parents see only<br/>their own children (/my-children)"]
    single --> view
```

## 5. Branch and module permissions for one request

The three rules multiply: a module must be on for the school, a role must give the right, and the record must be in a campus the user has. This is the same check as the README's "Every request to a school's domain" diagram, shown per action.

```mermaid
flowchart LR
    req(["One request to a module"]) --> mod{"Module on for this school?<br/>core always; paid by subscription"}
    mod -- no --> e1["403 MODULE_NOT_ENABLED"]
    mod -- yes --> right{"A role gives the right<br/>(View, Create, Edit, Delete,<br/>Approve, Export)?"}
    right -- no --> e2["403"]
    right -- yes --> camp{"Campus assigned to the user?"}
    camp -- no --> e3["403"]
    camp -- yes --> ok["Allowed; query filters limit rows<br/>to the school and campuses"]
```
