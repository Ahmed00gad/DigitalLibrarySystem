Digital Library System

CS312 – Modern Development Tools

Group 30 – Final Integrated Project

1. Project Description

The Digital Library System is a Windows desktop application developed to manage library operations. It helps users manage books, members, borrowing, returning, fines, reports, and library statistics. The system uses SQL Server to store data and includes TCP networking and background processing.

2. Problem Definition

Managing a library manually can cause problems such as incorrect records, lost information, difficulty finding available books, and errors in tracking borrowed and overdue books. This project provides a digital solution to make library management easier and more organized.

3. Project Objectives

* Organize library books and member records.
* Simplify borrowing and returning operations.
* Track book availability and overdue loans.
* Calculate overdue fines.
* Store and retrieve data using SQL Server.
* Generate reports and statistics.
* Support TCP client and server communication.
* Perform background operations without unnecessarily blocking the user interface.

4. Target Users and Main Actors

* Administrator: Manages library records and operations.
* Librarian: Manages books, members, borrowing, returning, and reports.
* Regular User: Uses the application according to the available system functionality.
* Network Client: Connects to the server to request library information.

5. Main Functional Requirements

* User login and logout.
* Add, view, update, and delete books.
* Register, update, and delete members.
* Search and filter library records.
* Check book availability.
* Borrow and return books.
* Track overdue loans and calculate fines.
* Display dashboard statistics and charts.
* Generate and export reports.
* Start and stop the TCP server.
* Connect and disconnect TCP clients.
* Send network commands and receive responses.
* Broadcast library announcements.
* Run and cancel background inventory audits.

6. Main Project Modules and Features

Dashboard

Displays total books, available copies, active members, active loans, overdue loans, fines, and library charts.

Books Catalog

Provides book management, search, category filtering, availability filtering, and CSV export.

Members

Provides member registration, editing, deletion, membership filtering, and status management.

Circulation and Loans

Manages borrowing, returning, overdue loans, and fine calculations.

Reports and Analytics

Displays library statistics, popular books, borrowing trends, and executive reports. Reports can be exported to files.

Network and Background Tasks

Provides TCP server and client communication, multiple client connections, announcements, inventory auditing, progress reporting, and cancellation.

7. Technologies Used

* C#
* .NET 10
* Windows Forms
* Microsoft Visual Studio
* SQL Server Express LocalDB
* ADO.NET
* Microsoft.Data.SqlClient
* SQL
* GDI+
* Object-Oriented Programming
* TCP/IP
* Task Parallel Library
* Git and GitHub

8. Project Structure

* GUI: Windows Forms, custom controls, and dialogs.
* Models: Application entities and data models.
* Data: Database connection and initialization.
* Repositories: Database operations.
* Services: Business logic and background operations.
* Network: TCP server and client implementations.
* Exceptions: Application exception classes.
* Tests: Database, networking, and inventory audit tests.
* Database.sql: Database setup script.
* DigitalLibrarySystem.sln: Visual Studio solution.

9. ADO.NET and Database Features

The application uses ADO.NET to connect to SQL Server and manage library records.

The database implementation includes:

* SqlConnection
* SqlCommand
* SqlDataReader
* SqlDataAdapter
* DataTable
* DataGridView data binding
* Parameterized SQL queries
* ExecuteReader
* ExecuteScalar
* ExecuteNonQuery
* Primary and foreign keys
* CRUD operations
* Input validation
* Database transactions
* Exception handling

Borrowing and returning operations use database transactions with BeginTransaction, Commit, and Rollback to maintain data consistency.

10. Advanced GUI and GDI+

The application uses Windows Forms controls and event handling.

It includes DataGridView controls, custom dialogs, buttons, text boxes, combo boxes, context menus, filtering, and custom cell painting.

GDI+ is used for custom charts, dashboard statistics, and graphical interface elements.

11. Build and Run Instructions

1. Install Visual Studio with support for .NET 10.
2. Install the .NET desktop development workload.
3. Install the .NET 10 SDK.
4. Install SQL Server Express LocalDB.
5. Download or clone this repository.
6. Open DigitalLibrarySystem.sln in Visual Studio.
7. Restore NuGet packages.
8. Set LibraryManagementSystem as the Startup Project.
9. Select Build > Build Solution.
10. Press F5 to run the application.

Demo Accounts

Administrator:

* Username: admin
* Password: admin123

Regular User:

* Username: user
* Password: 123456

These accounts are for demonstration purposes only.

12. Database Setup Instructions

Default SQL Server instance:

(localdb)\MSSQLLocalDB

Database name:

DigitalLibrarySystem

The application uses Windows integrated authentication. The database, required tables, and sample records are created automatically on the first launch.

Database.sql is also provided for manual database setup using SQL Server Management Studio with GO batch support.

An alternative SQL Server connection string can be configured using the DLS_SQL_CONNECTION environment variable. The connection must have the required database creation permissions.

The old SQLite database is not imported or deleted. The application uses a SQL Server database.

13. TCP Server Startup Instructions

1. Run the application and log in.
2. Open the Network & Background Tasks tab.
3. Set the server port to 8888.
4. Click Start Server.
5. Check the server status.
6. The server is ready to accept local TCP client connections.
7. Click Stop Server to stop the server when finished.

14. TCP Client Connection Instructions

1. Open the Network & Background Tasks tab.
2. Enter 127.0.0.1 as the client host.
3. Enter 8888 as the port.
4. Click Connect.
5. Enter a supported command.
6. Click Send.
7. View the server response.
8. Click Disconnect to close the connection.

To test multiple clients, open a second instance of the application and connect to the same server without starting another server.

15. IP Address and Port Configuration

Setting	Value
Server IP Address	127.0.0.1
Client Host	127.0.0.1
Default Port	8888
Protocol	TCP
Encoding	UTF-8
Connection Type	Localhost

The server uses loopback networking for local classroom demonstrations. It is not intended to be exposed to the internet because the TCP protocol does not include independent authentication.

16. Network Application Features

The TCP server supports multiple clients and persistent connections. Clients can send multiple commands without reconnecting after every request.

Supported commands include:

Command	Description
PING	Checks server availability
HELP	Displays available commands
SEARCH Clean Code	Searches for books
CHECK 978-0132350884	Checks book availability
STATS	Displays library statistics
QUIT	Ends the connection

The server also supports broadcasting library announcements to connected clients.

Network commands use the existing library services and SQL Server database. The network component is integrated into the main application.

Overdue borrower information is available through the local application interface rather than being exposed through TCP commands.

17. Multithreading and Asynchronous Programming

The project uses asynchronous programming and background tasks to improve application responsiveness.

* async and await for asynchronous operations.
* Task.Run for background inventory processing and independent client handling.
* AcceptTcpClientAsync for accepting TCP connections.
* Asynchronous network reading and writing.
* CancellationTokenSource for cooperative cancellation.
* Progress for reporting inventory audit progress.
* InvokeRequired and BeginInvoke for safe UI updates.
* lock for protecting shared server and client information.
* SemaphoreSlim for synchronized network writing.

The inventory audit processes real book records and supports progress reporting and cancellation.

To test this feature:

1. Open Network & Background Tasks.
2. Click Run Inventory Audit.
3. Observe the progress bar.
4. Move the application window or switch between tabs.
5. Click Cancel Audit to cancel the operation.
6. Run the audit again and allow it to finish.

18. Exception Handling and Reliability

The application uses exception handling to manage database errors, network connection problems, invalid operations, and background task errors.

Database transactions help maintain consistent records. Parameterized queries are used to reduce SQL injection risks.

The application also handles client disconnections, cancellation requests, and server shutdown.

19. Testing Instructions

Open Visual Studio and select Test > Run All Tests.

The automated tests include database operations, borrowing transactions, rollback cases, network communication, and inventory auditing.

SQL Server LocalDB is required for database tests.

Manual testing checklist:

* Build and run the application.
* Test login and logout.
* Add, edit, and delete a test book.
* Register and update a test member.
* Test search and filtering.
* Borrow and return a book.
* Check dashboard statistics and reports.
* Test data persistence after restarting.
* Start and stop the TCP server.
* Connect two TCP clients.
* Test network commands and broadcasting.
* Test disconnection and reconnection.
* Run and cancel the inventory audit.
* Check application responsiveness and error handling.

20. Project Documentation

Additional project information is available in:

* CS312_Group30_Documentation_Final.docx
* PHASE3_GUIDE_AR.md
* Database.sql

This repository contains the integrated project source code, database scripts, tests, and documentation.

Course Information

* Course Code: CS312
* Course Name: Modern Development Tools
* Group: 30
* Project: Digital Library System
* University: Misr University for Science and Technology (MUST)

Conclusion

The Digital Library System combines Windows Forms, C# programming, object-oriented programming, ADO.NET, SQL Server, graphics, multithreading, asynchronous operations, and TCP networking in one integrated library management application.
