Users
  UserId         uniqueidentifier  PK
  Username       nvarchar(25)      NOT NULL, UNIQUE
  DisplayName    nvarchar(100)     NOT NULL

Lists
  ListId         uniqueidentifier  PK
  OwnerUserId    uniqueidentifier  NOT NULL, FK -> Users
  ListName       nvarchar(50)      NOT NULL
  Occasion       nvarchar(50)      NULL
  Description    nvarchar(200)     NULL
  Visibility     int           NOT NULL, default 0   (0 Private, 1 Public, 2 GroupShared)
  CreatedAt      datetime2         NOT NULL (UTC)

ListItems
  ListItemId     uniqueidentifier  PK
  ListId         uniqueidentifier  NOT NULL, FK -> Lists (cascade delete)
  ItemName       nvarchar(200)S     NOT NULL
  Url            nvarchar(2048)    NULL
  Price          decimal(10,2)     NULL, CHECK (Price >= 0)
  Owned          Bit           NOT NULL, default 0   (0 Private, 1 Public)
  CreatedAt      datetime2         NOT NULL (UTC)

Groups
  GroupId        uniqueidentifier  PK
  OwnerUserId    uniqueidentifier  NOT NULL, FK -> Users
  GroupName      nvarchar(50)      NOT NULL
  Description    nvarchar(200)     NULL

ListAccessors
  ListId         uniqueidentifier  FK -> Lists
  GroupId        uniqueidentifier  FK -> Groups
  PK (ListId, GroupId)

GroupMembers
  GroupId        uniqueidentifier  FK -> Groups
  UserId         uniqueidentifier  FK -> Users
  PK (GroupId, UserId)