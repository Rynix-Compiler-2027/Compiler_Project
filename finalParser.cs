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
        //lexeme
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
        // HELPERS functions

        // Lookahead/lookup technique
        bool Is(Token_Class t)
        {
            return InputPointer < TokenStream.Count &&
                   TokenStream[InputPointer].token_type == t;
        }

        bool Add(Node parent, Node child)
        {
            if (child == null)
                return false;
            parent.Children.Add(child);
            return true;
        }

        void ReportError(string message)
        {
            if (InputPointer == lastErrorPos)
                return;
            lastErrorPos = InputPointer;
            Errors.Error_List.Add(message + "\r\n");
        }
        string Found()
        {
            if (InputPointer < TokenStream.Count)
                return "'" + TokenStream[InputPointer].lex + "'";
            return "end of input";
        }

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

        void SyntaxError(string expected)
        {
            ReportError("Parsing Error: Expected " + expected + " but found " + Found());
        }

        bool IsTopLevelStart()
        {
            return Is(Token_Class.Variable) || Is(Token_Class.Val) ||
                   Is(Token_Class.Fun) || Is(Token_Class.Class);
        }

        bool IsStatementStart()
        {
            return Is(Token_Class.Variable) || Is(Token_Class.Val) ||
                   Is(Token_Class.Identifier) || Is(Token_Class.If) ||
                   Is(Token_Class.While) || Is(Token_Class.For) ||
                   Is(Token_Class.Return) || Is(Token_Class.Break) ||
                   Is(Token_Class.Continue) || Is(Token_Class.Print);
        }

        bool IsClassMemberStart()
        {
            return Is(Token_Class.Variable) || Is(Token_Class.Fun) ||
                   Is(Token_Class.Init);
        }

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

        Node Program()
        {
            Node node = new Node("Program");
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
                InputPointer++;
                while (InputPointer < TokenStream.Count && !IsTopLevelStart())
                    InputPointer++;

                return null;
            }

            return node;
        }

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
            else if (IsExpressionStart() && !Is(Token_Class.Identifier))
            {
                SyntaxError("'=' before the initial value");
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

        Node StatementList()
        {
            Node node = new Node("StatementList");

            if (!IsStatementStart() && InputPointer < TokenStream.Count &&
                !Is(Token_Class.RBrace) && !Is(Token_Class.Fun) &&
                !Is(Token_Class.Class) && !Is(Token_Class.Init) &&
                !Is(Token_Class.Else))
            {
                if (Is(Token_Class.RParenthesis))
                    ReportError("Parsing Error: Unmatched ')' : there is no '(' for it");
                else if (Is(Token_Class.RBracket))
                    ReportError("Parsing Error: Unmatched ']' : there is no '[' for it");
                else
                    ReportError("Parsing Error: Unexpected " + Found() + " : expected a statement or '}'");

                InputPointer++;
                while (InputPointer < TokenStream.Count && !IsStatementStart() &&
                       !Is(Token_Class.RBrace) && !Is(Token_Class.Fun) &&
                       !Is(Token_Class.Class) && !Is(Token_Class.Init) &&
                       !Is(Token_Class.Else))
                    InputPointer++;
            }

            if (IsStatementStart())
            {
                Add(node, Statement());
                Add(node, StatementList());
            }
            // else epsilon

            return node;
        }

        Node Statement()
        {
            Node node = new Node("Statement");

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
                Add(node, IfStatement());
            }
            else if (current == Token_Class.While)
            {
                Add(node, WhileStatement());
            }
            else if (current == Token_Class.For)
            {
                Add(node, ForStatement());
            }
            else if (current == Token_Class.Return)
            {
                Add(node, ReturnStatement());
            }
            else if (current == Token_Class.Break)
            {
                Add(node, BreakStatement());
            }
            else if (current == Token_Class.Continue)
            {
                Add(node, ContinueStatement());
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

        Node IfStatement()
        {
            Node node = new Node("IfStatement");

            Add(node, match(Token_Class.If));
            Add(node, Expression());
            Add(node, Block());
            Add(node, ElseClause());

            return node;
        }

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

        Node WhileStatement()
        {
            Node node = new Node("WhileStatement");

            Add(node, match(Token_Class.While));
            Add(node, Expression());
            Add(node, Block());

            return node;
        }

        Node ForStatement()
        {
            Node node = new Node("ForStatement");

            Add(node, match(Token_Class.For));
            Add(node, match(Token_Class.Identifier));
            Add(node, match(Token_Class.In));
            Add(node, Expression());
            Add(node, RangeOpt());
            Add(node, Block());

            return node;
        }
        Node RangeOpt()
        {
            Node node = new Node("RangeOpt");

            if (Is(Token_Class.RangeOp))
            {
                Add(node, match(Token_Class.RangeOp));
                Add(node, Expression());
            }
            // else epsilon

            return node;
        }

        Node ReturnStatement()
        {
            Node node = new Node("ReturnStatement");

            Add(node, match(Token_Class.Return));
            Add(node, Expression());

            return node;
        }
        Node PrintStatement()
        {
            Node node = new Node("PrintStatement");

            Add(node, match(Token_Class.Print));
            Add(node, match(Token_Class.LParenthesis));
            Add(node, Expression());
            Add(node, match(Token_Class.RParenthesis));

            return node;
        }

        Node BreakStatement()
        {
            Node node = new Node("BreakStatement");

            Add(node, match(Token_Class.Break));

            return node;
        }
        Node ContinueStatement()
        {
            Node node = new Node("ContinueStatement");

            Add(node, match(Token_Class.Continue));

            return node;
        }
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
            else if (Is(Token_Class.Colon))
            {
                ReportError("Parsing Error: Missing 'var' or 'val' before '"
                    + TokenStream[InputPointer - 1].lex
                    + "' : a declaration must start with 'var' or 'val'");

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

        Node ArrayLiteral()
        {
            Node node = new Node("ArrayLiteral");

            Add(node, match(Token_Class.LBracket));
            Add(node, ArgumentList());
            Add(node, match(Token_Class.RBracket));

            return node;
        }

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

        public Node match(Token_Class ExpectedToken)
        {
            if (InputPointer < TokenStream.Count &&
                ExpectedToken == TokenStream[InputPointer].token_type)
            {
                
                Node newNode = new Node(ExpectedToken.ToString(), TokenStream[InputPointer].lex);
                   InputPointer++;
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
