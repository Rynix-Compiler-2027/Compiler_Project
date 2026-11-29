using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JASON_Compiler
{
    public class Node
    {
        public List<Node> Children = new List<Node>();

        public string Name;
        public Node(string N)
        {
            this.Name = N;
        }
    }

    public class Parser
    {
        int InputPointer = 0;
        List<Token> TokenStream;
        public Node root;

        // Position of the last reported error. Used so that one bad token
        // produces ONE error message instead of a chain of follow-up errors.
        int lastErrorPos = -1;

        public Node StartParsing(List<Token> TokenStream)
        {
            this.InputPointer = 0;
            this.TokenStream = TokenStream;
            root = Program();

            if (root != null && Errors.Error_List.Count == 0)
                MessageBox.Show("Success");

            return root;
        }

        // ------------------------------------------------------------------
        // HELPERS
        // ------------------------------------------------------------------

        // Lookahead: is the current token of the given class?
        bool Is(Token_Class t)
        {
            return InputPointer < TokenStream.Count &&
                   TokenStream[InputPointer].token_type == t;
        }

        // Adds a child to its parent. A null child (a part that had an error)
        // is simply not added, and parsing carries on.
        bool Add(Node parent, Node child)
        {
            if (child == null)
                return false;
            parent.Children.Add(child);
            return true;
        }

        // Core error reporting: ONE error per token position, so a single
        // mistake does not produce a chain of follow-up errors.
        void ReportError(string message)
        {
            if (InputPointer == lastErrorPos)
                return;
            lastErrorPos = InputPointer;
            Errors.Error_List.Add(message + "\r\n");
        }

        // Text of the current token for error messages.
        string Found()
        {
            if (InputPointer < TokenStream.Count)
                return "'" + TokenStream[InputPointer].lex + "'";
            return "end of input";
        }

        // Readable name of a token class for error messages.
        string Pretty(Token_Class t)
        {
            switch (t)
            {
                case Token_Class.LBrace: return "'{'";
                case Token_Class.RBrace: return "'}'";
                case Token_Class.LParenthesis: return "'('";
                case Token_Class.RParenthesis: return "')'";
                case Token_Class.LBracket: return "'['";
                case Token_Class.RBracket: return "']'";
                case Token_Class.Colon: return "':'";
                case Token_Class.Comma: return "','";
                case Token_Class.Dot: return "'.'";
                case Token_Class.AssignOp: return "'='";
                case Token_Class.RangeOp: return "'..'";
                case Token_Class.LessThanOp: return "'<'";
                case Token_Class.GreaterThanOp: return "'>'";
                case Token_Class.Variable: return "'var'";
                case Token_Class.Val: return "'val'";
                case Token_Class.Fun: return "'fun'";
                case Token_Class.Class: return "'class'";
                case Token_Class.If: return "'if'";
                case Token_Class.Else: return "'else'";
                case Token_Class.While: return "'while'";
                case Token_Class.For: return "'for'";
                case Token_Class.In: return "'in'";
                case Token_Class.Return: return "'return'";
                case Token_Class.Init: return "'init'";
                case Token_Class.New: return "'new'";
                case Token_Class.Input: return "'input'";
                case Token_Class.Print: return "'print'";
                case Token_Class.Break: return "'break'";
                case Token_Class.Continue: return "'continue'";
                default: return t.ToString();
            }
        }

        // Reports "Expected <something> but found <current token>".
        void SyntaxError(string expected)
        {
            ReportError("Parsing Error: Expected " + expected + " but found " + Found());
        }

        // FIRST(TopLevel) = { var, val, fun, class }
        bool IsTopLevelStart()
        {
            return Is(Token_Class.Variable) || Is(Token_Class.Val) ||
                   Is(Token_Class.Fun) || Is(Token_Class.Class);
        }

        // FIRST(Statement) = { var, val, Identifier, if, while, for,
        //                      return, print }
        // (break / continue are NOT here: they only start a statement inside a loop)
        bool IsStatementStart()
        {
            return Is(Token_Class.Variable) || Is(Token_Class.Val) ||
                   Is(Token_Class.Identifier) || Is(Token_Class.If) ||
                   Is(Token_Class.While) || Is(Token_Class.For) ||
                   Is(Token_Class.Return) || Is(Token_Class.Print);
        }

        // FIRST(LoopBodyStatement) = FIRST(Statement) + { break, continue }
        bool IsLoopStatementStart()
        {
            return IsStatementStart() || Is(Token_Class.Break) || Is(Token_Class.Continue);
        }

        // FIRST(ClassMember) = { var, fun, init }
        bool IsClassMemberStart()
        {
            return Is(Token_Class.Variable) || Is(Token_Class.Fun) ||
                   Is(Token_Class.Init);
        }

        // FIRST(Expression)
        bool IsExpressionStart()
        {
            return Is(Token_Class.MinusOp) ||
                   Is(Token_Class.Identifier) || Is(Token_Class.IntegerLiteral) ||
                   Is(Token_Class.FloatLiteral) || Is(Token_Class.StringLiteral) ||
                   Is(Token_Class.CharLiteral) || Is(Token_Class.True) ||
                   Is(Token_Class.False) || Is(Token_Class.Null) ||
                   Is(Token_Class.LParenthesis) || Is(Token_Class.LBracket) ||
                   Is(Token_Class.New) || Is(Token_Class.Input);
        }

        bool IsRelOp()
        {
            return Is(Token_Class.EqualOp) || Is(Token_Class.NotEqualOp) ||
                   Is(Token_Class.LessThanOp) || Is(Token_Class.GreaterThanOp) ||
                   Is(Token_Class.LessThanOrEqualOp) || Is(Token_Class.GreaterThanOrEqualOp);
        }

        // ------------------------------------------------------------------
        // Program -> TopLevel Program | epsilon
        // TopLevel -> VariableDeclaration | ConstantDeclaration
        //           | FunctionDeclaration | ClassDeclaration
        // ------------------------------------------------------------------
        Node Program()
        {
            Node node = new Node("Program");

            // InputPointer is 0 only on the very first call of a parsing run
            // (every later call comes after at least one token was consumed),
            // so this resets the error tracking for each new run.
            if (InputPointer == 0)
                lastErrorPos = -1;

            if (InputPointer >= TokenStream.Count)
                return node; // epsilon

            Add(node, TopLevel());
            Add(node, Program());

            return node;
        }

        Node TopLevel()
        {
            Node node = new Node("TopLevel");

            if (Is(Token_Class.Variable))
            {
                Add(node, VariableDeclaration());
            }
            else if (Is(Token_Class.Val))
            {
                Add(node, ConstantDeclaration());
            }
            else if (Is(Token_Class.Fun))
            {
                Add(node, FunctionDeclaration());
            }
            else if (Is(Token_Class.Class))
            {
                Add(node, ClassDeclaration());
            }
            else
            {
                SyntaxError("'var', 'val', 'fun' or 'class'");

                // Recovery: skip the bad token, then everything up to the
                // next token that can start a top-level declaration.
                InputPointer++;
                while (InputPointer < TokenStream.Count && !IsTopLevelStart())
                    InputPointer++;

                return null;
            }

            return node;
        }
        // Variable / Constant Declarations
        // VariableDeclaration -> var Identifier VarTail
        // VarTail             -> : Type InitOpt | = Expression
        // InitOpt             -> = Expression | epsilon
        // ConstantDeclaration -> val Identifier : Type = Expression
        Node VariableDeclaration()
        {
            Node node = new Node("VariableDeclaration");

            Add(node, match(Token_Class.Variable));
            Add(node, match(Token_Class.Identifier));
            Add(node, VarTail());

            return node;
        }

        Node VarTail()
        {
            Node node = new Node("VarTail");

            if (Is(Token_Class.Colon))
            {
                Add(node, match(Token_Class.Colon));
                Add(node, Type());
                Add(node, InitOpt());
            }
            else if (Is(Token_Class.AssignOp))
            {
                Add(node, match(Token_Class.AssignOp));
                Add(node, Expression());
            }
            else
            {
                SyntaxError("':' or '='");
                return null;
            }

            return node;
        }

        Node InitOpt()
        {
            Node node = new Node("InitOpt");

            if (Is(Token_Class.AssignOp))
            {
                Add(node, match(Token_Class.AssignOp));
                Add(node, Expression());
            }
            // A token that starts a value (a literal, '(', '[', '-', new, input ...)
            // can never legally follow a declaration, so the '=' was forgotten.
            // (Identifier is excluded: it may start the next statement.)
            else if (IsExpressionStart() && !Is(Token_Class.Identifier))
            {
                SyntaxError("'=' before the initial value");

                // Recovery: parse the value as if '=' had been written.
                Add(node, Expression());
            }
            // else epsilon

            return node;
        }

        Node ConstantDeclaration()
        {
            Node node = new Node("ConstantDeclaration");

            Add(node, match(Token_Class.Val));
            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.Colon));
            Add(node, Type());
            Add(node, match(Token_Class.AssignOp));
            Add(node, Expression());

            return node;
        }

        // ------------------------------------------------------------------
        // Type -> Int | Float | Bool | Char | String | Array < Type > | Identifier
        // ------------------------------------------------------------------
        Node Type()
        {
            Node node = new Node("Type");

            if (InputPointer >= TokenStream.Count)
            {
                SyntaxError("a type");
                return null;
            }

            Token_Class current = TokenStream[InputPointer].token_type;

            if (current == Token_Class.Integer || current == Token_Class.Float ||
                current == Token_Class.Boolean || current == Token_Class.Character ||
                current == Token_Class.String || current == Token_Class.Identifier)
            {
                Add(node, match(current));
            }
            else if (current == Token_Class.Array)
            {
                Add(node, match(Token_Class.Array));
                Add(node, match(Token_Class.LessThanOp));
                Add(node, Type());
                Add(node, match(Token_Class.GreaterThanOp));
            }
            else
            {
                SyntaxError("a type");
                return null;
            }

            return node;
        }

        // ------------------------------------------------------------------
        // Functions
        // FunctionDeclaration -> fun Identifier ( ParameterList ) : ReturnTypeValue Block
        // ReturnTypeValue     -> Type | Void
        // ParameterList       -> Parameter ParameterTail | epsilon
        // ParameterTail       -> , Parameter ParameterTail | epsilon
        // Parameter           -> Identifier : Type
        // ------------------------------------------------------------------
        Node FunctionDeclaration()
        {
            Node node = new Node("FunctionDeclaration");

            Add(node, match(Token_Class.Fun));
            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.LParenthesis));
            Add(node, ParameterList());
            Add(node, match(Token_Class.RParenthesis));
            Add(node, match(Token_Class.Colon));
            Add(node, ReturnTypeValue());
            Add(node, Block());

            return node;
        }

        Node ReturnTypeValue()
        {
            Node node = new Node("ReturnTypeValue");

            if (Is(Token_Class.Void))
            {
                Add(node, match(Token_Class.Void));
            }
            else
            {
                Add(node, Type());
            }

            return node;
        }

        Node ParameterList()
        {
            Node node = new Node("ParameterList");

            if (Is(Token_Class.Identifier))
            {
                Add(node, Parameter());
                Add(node, ParameterTail());
            }
            // else epsilon

            return node;
        }

        Node ParameterTail()
        {
            Node node = new Node("ParameterTail");

            if (Is(Token_Class.Comma))
            {
                Add(node, match(Token_Class.Comma));
                Add(node, Parameter());
                Add(node, ParameterTail());
            }
            // else epsilon

            return node;
        }

        Node Parameter()
        {
            Node node = new Node("Parameter");

            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.Colon));
            Add(node, Type());

            return node;
        }

        // ------------------------------------------------------------------
        // Classes
        // ClassDeclaration       -> class Identifier { ClassMemberList }
        // ClassMemberList        -> ClassMember ClassMemberList | epsilon
        // ClassMember            -> FieldDeclaration | FunctionDeclaration
        //                         | ConstructorDeclaration
        // FieldDeclaration       -> var Identifier : Type
        // ConstructorDeclaration -> init ( ParameterList ) Block
        // ------------------------------------------------------------------
        Node ClassDeclaration()
        {
            Node node = new Node("ClassDeclaration");

            Add(node, match(Token_Class.Class));
            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.LBrace));
            Add(node, ClassMemberList());
            Add(node, match(Token_Class.RBrace));

            return node;
        }

        Node ClassMemberList()
        {
            Node node = new Node("ClassMemberList");

            // Recovery: junk inside the class body is reported and skipped
            // up to the next member, the closing '}' or a new class.
            if (!IsClassMemberStart() && InputPointer < TokenStream.Count &&
                !Is(Token_Class.RBrace) && !Is(Token_Class.Class))
            {
                SyntaxError("a class member ('var', 'fun' or 'init') or '}'");

                InputPointer++;
                while (InputPointer < TokenStream.Count && !IsClassMemberStart() &&
                       !Is(Token_Class.RBrace) && !Is(Token_Class.Class))
                    InputPointer++;
            }

            if (IsClassMemberStart())
            {
                Add(node, ClassMember());
                Add(node, ClassMemberList());
            }
            // else epsilon

            return node;
        }

        Node ClassMember()
        {
            Node node = new Node("ClassMember");

            if (Is(Token_Class.Variable))
            {
                Add(node, FieldDeclaration());
            }
            else if (Is(Token_Class.Fun))
            {
                Add(node, FunctionDeclaration());
            }
            else if (Is(Token_Class.Init))
            {
                Add(node, ConstructorDeclaration());
            }
            else
            {
                SyntaxError("a class member ('var', 'fun' or 'init')");
                return null;
            }

            return node;
        }

        Node FieldDeclaration()
        {
            Node node = new Node("FieldDeclaration");

            Add(node, match(Token_Class.Variable));
            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.Colon));
            Add(node, Type());

            return node;
        }

        Node ConstructorDeclaration()
        {
            Node node = new Node("ConstructorDeclaration");

            Add(node, match(Token_Class.Init));
            Add(node, match(Token_Class.LParenthesis));
            Add(node, ParameterList());
            Add(node, match(Token_Class.RParenthesis));
            Add(node, Block());

            return node;
        }
        // Blocks and Statements
        // Block         -> { StatementList }
        // StatementList -> Statement StatementList | epsilon
        Node Block()
        {
            Node node = new Node("Block");

            Add(node, match(Token_Class.LBrace));
            Add(node, StatementList());

            if (Is(Token_Class.RBrace))
                Add(node, match(Token_Class.RBrace));
            else if (Is(Token_Class.Else))
                ReportError("Parsing Error: Missing '}' before 'else' (the block before it is not closed)");
            else
                ReportError("Parsing Error: Missing '}' to close the block, but found " + Found());

            return node;
        }

        // Recovery helper: a token that can neither start a statement nor close
        // the block is reported and skipped, up to the next statement, the
        // closing '}', or a token that starts a new declaration.
        // inLoop = true when we are inside a loop body (break / continue are
        // valid statements there).
        // ('else' is left alone: it means the block before it was not closed,
        //  and Block reports that.)
        void SkipJunkInBlock(bool inLoop)
        {
            if (!(inLoop ? IsLoopStatementStart() : IsStatementStart()) &&
                InputPointer < TokenStream.Count &&
                !Is(Token_Class.RBrace) && !Is(Token_Class.Fun) &&
                !Is(Token_Class.Class) && !Is(Token_Class.Init) &&
                !Is(Token_Class.Else))
            {
                if (Is(Token_Class.Break) || Is(Token_Class.Continue))
                    ReportError("Parsing Error: '" + TokenStream[InputPointer].lex
                        + "' is only allowed inside a loop (while / for)");
                else if (Is(Token_Class.RParenthesis))
                    ReportError("Parsing Error: Unmatched ')' : there is no '(' for it");
                else if (Is(Token_Class.RBracket))
                    ReportError("Parsing Error: Unmatched ']' : there is no '[' for it");
                else
                    ReportError("Parsing Error: Unexpected " + Found() + " : expected a statement or '}'");

                InputPointer++;
                while (InputPointer < TokenStream.Count &&
                       !(inLoop ? IsLoopStatementStart() : IsStatementStart()) &&
                       !Is(Token_Class.RBrace) && !Is(Token_Class.Fun) &&
                       !Is(Token_Class.Class) && !Is(Token_Class.Init) &&
                       !Is(Token_Class.Else))
                    InputPointer++;
            }
        }

        // StatementList -> Statement StatementList | epsilon
        Node StatementList()
        {
            Node node = new Node("StatementList");

            SkipJunkInBlock(false);

            if (IsStatementStart())
            {
                int before = InputPointer;
                Add(node, Statement());
                if (InputPointer == before)   // safety net: never loop without consuming
                    InputPointer++;
                Add(node, StatementList());
            }
            // else epsilon

            return node;
        }

        // Statement -> NonLoopStatement
        Node Statement()
        {
            Node node = new Node("Statement");

            if (InputPointer >= TokenStream.Count)
            {
                SyntaxError("a statement");
                return null;
            }

            Add(node, NonLoopStatement());

            return node;
        }

        // NonLoopStatement -> VariableDeclaration | ConstantDeclaration
        //                   | IdentifierStatement | IfStatement | ForStatement
        //                   | WhileStatement | ReturnStatement | PrintStatement
        Node NonLoopStatement()
        {
            Node node = new Node("NonLoopStatement");

            Token_Class current = TokenStream[InputPointer].token_type;

            if (current == Token_Class.Variable)
            {
                Add(node, VariableDeclaration());
            }
            else if (current == Token_Class.Val)
            {
                Add(node, ConstantDeclaration());
            }
            else if (current == Token_Class.Identifier)
            {
                Add(node, IdentifierStatement());
            }
            else if (current == Token_Class.If)
            {
                Add(node, IfStatement());
            }
            else if (current == Token_Class.For)
            {
                Add(node, ForStatement());
            }
            else if (current == Token_Class.While)
            {
                Add(node, WhileStatement());
            }
            else if (current == Token_Class.Return)
            {
                Add(node, ReturnStatement());
            }
            else if (current == Token_Class.Print)
            {
                Add(node, PrintStatement());
            }
            else
            {
                SyntaxError("a statement");
                return null;
            }

            return node;
        }

        // LoopStatement -> BreakStatement | ContinueStatement
        Node LoopStatement()
        {
            Node node = new Node("LoopStatement");

            if (Is(Token_Class.Break))
            {
                Add(node, BreakStatement());
            }
            else if (Is(Token_Class.Continue))
            {
                Add(node, ContinueStatement());
            }
            else
            {
                SyntaxError("'break' or 'continue'");
                return null;
            }

            return node;
        }

        // ------------------------------------------------------------------
        // Loop bodies (the ONLY place where break / continue are allowed)
        // LoopBlock         -> { LoopStatementList }
        // LoopStatementList -> LoopBodyStatement LoopStatementList | epsilon
        // LoopBodyStatement -> VariableDeclaration | ConstantDeclaration
        //                    | IdentifierStatement | LoopIfStatement
        //                    | ForStatement | WhileStatement | ReturnStatement
        //                    | PrintStatement | LoopStatement
        // LoopIfStatement   -> if Expression LoopBlock LoopElseClause
        // LoopElseClause    -> else LoopBlock | epsilon
        // ------------------------------------------------------------------
        Node LoopBlock()
        {
            Node node = new Node("LoopBlock");

            Add(node, match(Token_Class.LBrace));
            Add(node, LoopStatementList());

            if (Is(Token_Class.RBrace))
                Add(node, match(Token_Class.RBrace));
            else if (Is(Token_Class.Else))
                ReportError("Parsing Error: Missing '}' before 'else' (the block before it is not closed)");
            else
                ReportError("Parsing Error: Missing '}' to close the block, but found " + Found());

            return node;
        }

        Node LoopStatementList()
        {
            Node node = new Node("LoopStatementList");

            SkipJunkInBlock(true);

            if (IsLoopStatementStart())
            {
                int before = InputPointer;
                Add(node, LoopBodyStatement());
                if (InputPointer == before)   // safety net: never loop without consuming
                    InputPointer++;
                Add(node, LoopStatementList());
            }
            // else epsilon

            return node;
        }

        Node LoopBodyStatement()
        {
            Node node = new Node("LoopBodyStatement");

            if (InputPointer >= TokenStream.Count)
            {
                SyntaxError("a statement");
                return null;
            }

            Token_Class current = TokenStream[InputPointer].token_type;

            if (current == Token_Class.Variable)
            {
                Add(node, VariableDeclaration());
            }
            else if (current == Token_Class.Val)
            {
                Add(node, ConstantDeclaration());
            }
            else if (current == Token_Class.Identifier)
            {
                Add(node, IdentifierStatement());
            }
            else if (current == Token_Class.If)
            {
                Add(node, LoopIfStatement());
            }
            else if (current == Token_Class.For)
            {
                Add(node, ForStatement());
            }
            else if (current == Token_Class.While)
            {
                Add(node, WhileStatement());
            }
            else if (current == Token_Class.Return)
            {
                Add(node, ReturnStatement());
            }
            else if (current == Token_Class.Print)
            {
                Add(node, PrintStatement());
            }
            else if (current == Token_Class.Break || current == Token_Class.Continue)
            {
                Add(node, LoopStatement());
            }
            else
            {
                SyntaxError("a statement");
                return null;
            }

            return node;
        }

        Node LoopIfStatement()
        {
            Node node = new Node("LoopIfStatement");

            Add(node, match(Token_Class.If));
            Add(node, Expression());
            Add(node, LoopBlock());
            Add(node, LoopElseClause());

            return node;
        }

        Node LoopElseClause()
        {
            Node node = new Node("LoopElseClause");

            if (Is(Token_Class.Else))
            {
                Add(node, match(Token_Class.Else));
                Add(node, LoopBlock());
            }
            // else epsilon

            return node;
        }

        // IfStatement -> if Expression Block ElseClause
        Node IfStatement()
        {
            Node node = new Node("IfStatement");

            Add(node, match(Token_Class.If));
            Add(node, Expression());
            Add(node, Block());
            Add(node, ElseClause());

            return node;
        }

        // ElseClause -> else Block | epsilon
        Node ElseClause()
        {
            Node node = new Node("ElseClause");

            if (Is(Token_Class.Else))
            {
                Add(node, match(Token_Class.Else));
                Add(node, Block());
            }
            // else epsilon

            return node;
        }

        // WhileStatement -> while Expression LoopBlock
        Node WhileStatement()
        {
            Node node = new Node("WhileStatement");

            Add(node, match(Token_Class.While));
            Add(node, Expression());
            Add(node, LoopBlock());

            return node;
        }

        // ForStatement -> for Identifier in ForRange
        Node ForStatement()
        {
            Node node = new Node("ForStatement");

            Add(node, match(Token_Class.For));
            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.In));
            Add(node, ForRange());

            return node;
        }

        // ForRange -> Identifier LoopBlock
        //           | IntegerLiteral .. IntegerLiteral LoopBlock
        Node ForRange()
        {
            Node node = new Node("ForRange");

            if (Is(Token_Class.Identifier))
            {
                Add(node, match(Token_Class.Identifier));
                Add(node, LoopBlock());
            }
            else if (Is(Token_Class.IntegerLiteral))
            {
                Add(node, match(Token_Class.IntegerLiteral));
                Add(node, match(Token_Class.RangeOp));
                Add(node, match(Token_Class.IntegerLiteral));
                Add(node, LoopBlock());
            }
            else
            {
                SyntaxError("an identifier or an integer range (e.g. 1 .. 5)");
                return null;
            }

            return node;
        }

        // ReturnStatement -> return Expression
        Node ReturnStatement()
        {
            Node node = new Node("ReturnStatement");

            Add(node, match(Token_Class.Return));
            Add(node, Expression());

            return node;
        }

        // PrintStatement -> print ( Expression )
        Node PrintStatement()
        {
            Node node = new Node("PrintStatement");

            Add(node, match(Token_Class.Print));
            Add(node, match(Token_Class.LParenthesis));
            Add(node, Expression());
            Add(node, match(Token_Class.RParenthesis));

            return node;
        }

        // BreakStatement -> break
        Node BreakStatement()
        {
            Node node = new Node("BreakStatement");

            Add(node, match(Token_Class.Break));

            return node;
        }

        // ContinueStatement -> continue
        Node ContinueStatement()
        {
            Node node = new Node("ContinueStatement");

            Add(node, match(Token_Class.Continue));

            return node;
        }

        // ------------------------------------------------------------------
        // Identifier statements
        // IdentifierStatement     -> Identifier IdentifierStatementTail
        // IdentifierStatementTail -> = Expression
        //                          | . Identifier MemberStmtTail
        //                          | [ Expression ] = Expression
        //                          | ( ArgumentList )
        // MemberStmtTail          -> = Expression | ( ArgumentList )
        // ------------------------------------------------------------------
        Node IdentifierStatement()
        {
            Node node = new Node("IdentifierStatement");

            Add(node, match(Token_Class.Identifier));
            Add(node, IdentifierStatementTail());

            return node;
        }

        Node IdentifierStatementTail()
        {
            Node node = new Node("IdentifierStatementTail");

            if (Is(Token_Class.AssignOp))
            {
                Add(node, match(Token_Class.AssignOp));
                Add(node, Expression());
            }
            else if (Is(Token_Class.Dot))
            {
                Add(node, match(Token_Class.Dot));
                Add(node, match(Token_Class.Identifier));
                Add(node, MemberStmtTail());
            }
            else if (Is(Token_Class.LBracket))
            {
                Add(node, match(Token_Class.LBracket));
                Add(node, Expression());
                Add(node, match(Token_Class.RBracket));
                Add(node, match(Token_Class.AssignOp));
                Add(node, Expression());
            }
            else if (Is(Token_Class.LParenthesis))
            {
                Add(node, match(Token_Class.LParenthesis));
                Add(node, ArgumentList());
                Add(node, match(Token_Class.RParenthesis));
            }
            // No statement in the grammar is 'Identifier : ...' except a
            // declaration, so the 'var' / 'val' keyword is what is missing.
            else if (Is(Token_Class.Colon))
            {
                ReportError("Parsing Error: Missing 'var' or 'val' before '"
                    + TokenStream[InputPointer - 1].lex
                    + "' : a declaration must start with 'var' or 'val'");

                // Recovery: parse the rest as a declaration  ': Type [= Expression]'
                Add(node, match(Token_Class.Colon));
                Add(node, Type());
                Add(node, InitOpt());
            }
            else
            {
                SyntaxError("'=', '.', '[' or '('");
                return null;
            }

            return node;
        }

        Node MemberStmtTail()
        {
            Node node = new Node("MemberStmtTail");

            if (Is(Token_Class.AssignOp))
            {
                Add(node, match(Token_Class.AssignOp));
                Add(node, Expression());
            }
            else if (Is(Token_Class.LParenthesis))
            {
                Add(node, match(Token_Class.LParenthesis));
                Add(node, ArgumentList());
                Add(node, match(Token_Class.RParenthesis));
            }
            else
            {
                SyntaxError("'=' or '('");
                return null;
            }

            return node;
        }

        // ------------------------------------------------------------------
        // Expressions
        // Expression   -> AdditiveExpr RelTail
        // RelTail      -> RelOp AdditiveExpr | epsilon
        // RelOp        -> == | != | < | > | <= | >=
        // AdditiveExpr -> MultExpr AddTail
        // AddTail      -> AddOp MultExpr AddTail | epsilon
        // AddOp        -> + | -
        // MultExpr     -> UnaryExpr MultTail
        // MultTail     -> MulOp UnaryExpr MultTail | epsilon
        // MulOp        -> * | / | %
        // UnaryExpr    -> - SignedNum | Primary
        // SignedNum    -> IntegerLiteral | FloatLiteral
        // ------------------------------------------------------------------
        Node Expression()
        {
            Node node = new Node("Expression");

            Add(node, AdditiveExpr());
            Add(node, RelTail());

            return node;
        }

        Node RelTail()
        {
            Node node = new Node("RelTail");

            if (IsRelOp())
            {
                Add(node, RelOp());
                Add(node, AdditiveExpr());
            }
            // else epsilon

            return node;
        }

        Node RelOp()
        {
            Node node = new Node("RelOp");

            if (IsRelOp())
            {
                Add(node, match(TokenStream[InputPointer].token_type));
            }
            else
            {
                SyntaxError("a relational operator");
                return null;
            }

            return node;
        }

        Node AdditiveExpr()
        {
            Node node = new Node("AdditiveExpr");

            Add(node, MultExpr());
            Add(node, AddTail());

            return node;
        }

        Node AddTail()
        {
            Node node = new Node("AddTail");

            if (Is(Token_Class.PlusOp) || Is(Token_Class.MinusOp))
            {
                Add(node, AddOp());
                Add(node, MultExpr());
                Add(node, AddTail());
            }
            // else epsilon

            return node;
        }

        Node AddOp()
        {
            Node node = new Node("AddOp");

            if (Is(Token_Class.PlusOp) || Is(Token_Class.MinusOp))
            {
                Add(node, match(TokenStream[InputPointer].token_type));
            }
            else
            {
                SyntaxError("'+' or '-'");
                return null;
            }

            return node;
        }

        Node MultExpr()
        {
            Node node = new Node("MultExpr");

            Add(node, UnaryExpr());
            Add(node, MultTail());

            return node;
        }

        Node MultTail()
        {
            Node node = new Node("MultTail");

            if (Is(Token_Class.MultiplyOp) || Is(Token_Class.DivideOp) || Is(Token_Class.ModOp))
            {
                Add(node, MulOp());
                Add(node, UnaryExpr());
                Add(node, MultTail());
            }
            // else epsilon

            return node;
        }

        Node MulOp()
        {
            Node node = new Node("MulOp");

            if (Is(Token_Class.MultiplyOp) || Is(Token_Class.DivideOp) || Is(Token_Class.ModOp))
            {
                Add(node, match(TokenStream[InputPointer].token_type));
            }
            else
            {
                SyntaxError("'*', '/' or '%'");
                return null;
            }

            return node;
        }

        Node UnaryExpr()
        {
            Node node = new Node("UnaryExpr");

            if (Is(Token_Class.MinusOp))
            {
                Add(node, match(Token_Class.MinusOp));
                Add(node, SignedNum());
            }
            else
            {
                Add(node, Primary());
            }

            return node;
        }

        Node SignedNum()
        {
            Node node = new Node("SignedNum");

            if (Is(Token_Class.IntegerLiteral))
            {
                Add(node, match(Token_Class.IntegerLiteral));
            }
            else if (Is(Token_Class.FloatLiteral))
            {
                Add(node, match(Token_Class.FloatLiteral));
            }
            else
            {
                SyntaxError("an integer or float literal");
                return null;
            }

            return node;
        }

        // ------------------------------------------------------------------
        // Primary -> IntegerLiteral | FloatLiteral | StringLiteral
        //          | CharLiteral | true | false | null | ( Expression )
        //          | ArrayLiteral | new Identifier ( ArgumentList ) | input ( )
        //          | Identifier PrimaryIDTail
        //
        // PrimaryIDTail     -> ( ArgumentList ) | [ Expression ]
        //                    | . Identifier PrimaryMemberTail | epsilon
        // PrimaryMemberTail -> ( ArgumentList ) | epsilon
        // ------------------------------------------------------------------
        Node Primary()
        {
            Node node = new Node("Primary");

            if (InputPointer >= TokenStream.Count)
            {
                SyntaxError("an expression");
                return null;
            }

            Token_Class current = TokenStream[InputPointer].token_type;

            if (current == Token_Class.Identifier)
            {
                Add(node, match(Token_Class.Identifier));
                Add(node, PrimaryIDTail());
            }
            else if (current == Token_Class.IntegerLiteral ||
                current == Token_Class.FloatLiteral || current == Token_Class.StringLiteral ||
                current == Token_Class.CharLiteral || current == Token_Class.True ||
                current == Token_Class.False || current == Token_Class.Null)
            {
                Add(node, match(current));
            }
            else if (current == Token_Class.LParenthesis)
            {
                Add(node, match(Token_Class.LParenthesis));
                Add(node, Expression());
                Add(node, match(Token_Class.RParenthesis));
            }
            else if (current == Token_Class.LBracket)
            {
                Add(node, ArrayLiteral());
            }
            else if (current == Token_Class.New)
            {
                Add(node, match(Token_Class.New));
                Add(node, match(Token_Class.Identifier));
                Add(node, match(Token_Class.LParenthesis));
                Add(node, ArgumentList());
                Add(node, match(Token_Class.RParenthesis));
            }
            else if (current == Token_Class.Input)
            {
                Add(node, match(Token_Class.Input));
                Add(node, match(Token_Class.LParenthesis));
                Add(node, match(Token_Class.RParenthesis));
            }
            else
            {
                SyntaxError("an expression");
                return null;
            }

            return node;
        }

        Node PrimaryIDTail()
        {
            Node node = new Node("PrimaryIDTail");

            if (Is(Token_Class.LParenthesis))
            {
                Add(node, match(Token_Class.LParenthesis));
                Add(node, ArgumentList());
                Add(node, match(Token_Class.RParenthesis));
            }
            else if (Is(Token_Class.LBracket))
            {
                Add(node, match(Token_Class.LBracket));
                Add(node, Expression());
                Add(node, match(Token_Class.RBracket));
            }
            else if (Is(Token_Class.Dot))
            {
                Add(node, match(Token_Class.Dot));
                Add(node, match(Token_Class.Identifier));
                Add(node, PrimaryMemberTail());
            }
            // else epsilon

            return node;
        }

        Node PrimaryMemberTail()
        {
            Node node = new Node("PrimaryMemberTail");

            if (Is(Token_Class.LParenthesis))
            {
                Add(node, match(Token_Class.LParenthesis));
                Add(node, ArgumentList());
                Add(node, match(Token_Class.RParenthesis));
            }
            // else epsilon

            return node;
        }

        // ArrayLiteral -> [ ArgumentList ]
        Node ArrayLiteral()
        {
            Node node = new Node("ArrayLiteral");

            Add(node, match(Token_Class.LBracket));
            Add(node, ArgumentList());
            Add(node, match(Token_Class.RBracket));

            return node;
        }

        // ArgumentList -> Expression ArgumentTail | epsilon
        Node ArgumentList()
        {
            Node node = new Node("ArgumentList");

            if (IsExpressionStart())
            {
                Add(node, Expression());
                Add(node, ArgumentTail());
            }
            // else epsilon

            return node;
        }

        // ArgumentTail -> , Expression ArgumentTail | epsilon
        Node ArgumentTail()
        {
            Node node = new Node("ArgumentTail");

            if (Is(Token_Class.Comma))
            {
                Add(node, match(Token_Class.Comma));
                Add(node, Expression());
                Add(node, ArgumentTail());
            }
            // else epsilon

            return node;
        }

        // ------------------------------------------------------------------
        // match (fixed)
        // - correct token  : consumes it and returns its node
        // - wrong token    : reports "Expected X but found Y" and returns null.
        //                    The wrong token is NOT consumed, so the rule that
        //                    really needs it can still use it.
        // - end of input   : reports "Expected X but found end of input"
        // ------------------------------------------------------------------
        public Node match(Token_Class ExpectedToken)
        {
            if (InputPointer < TokenStream.Count &&
                ExpectedToken == TokenStream[InputPointer].token_type)
            {
                InputPointer++;
                Node newNode = new Node(ExpectedToken.ToString());

                return newNode;
            }

            SyntaxError(Pretty(ExpectedToken));
            return null;
        }

        public static TreeNode PrintParseTree(Node root)
        {
            TreeNode tree = new TreeNode("Parse Tree");
            TreeNode treeRoot = PrintTree(root);
            if (treeRoot != null)
                tree.Nodes.Add(treeRoot);
            return tree;
        }
        static TreeNode PrintTree(Node root)
        {
            if (root == null || root.Name == null)
                return null;
            TreeNode tree = new TreeNode(root.Name);
            if (root.Children.Count == 0)
                return tree;
            foreach (Node child in root.Children)
            {
                if (child == null)
                    continue;
                tree.Nodes.Add(PrintTree(child));
            }
            return tree;
        }
    }
}
