# Gera Janela.xaml (as colunas repetem estrutura)
def col(i, nome, icone, titulo, corpo):
    return f'''
    <Border x:Name="{nome}" Grid.Column="{i}" Style="{{StaticResource Vidro}}">
      <Grid Margin="16,14,16,14">
        <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="160"/><RowDefinition Height="*"/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
        <StackPanel Orientation="Horizontal"><TextBlock Style="{{StaticResource Ico}}" Text="{icone}" Foreground="{{DynamicResource Destaque}}" Margin="0,0,9,0"/><TextBlock x:Name="{nome}Titulo" Text="{titulo}" FontSize="17"/></StackPanel>
{corpo}
      </Grid>
    </Border>'''
def mini(n, rot):
    return f'''        <StackPanel Grid.Row="3">
          <DockPanel Margin="0,0,0,4"><TextBlock x:Name="{n}Val" DockPanel.Dock="Right" FontSize="12" Style="{{StaticResource Fraco}}"/><TextBlock x:Name="{n}Rot" Text="{rot}" FontSize="12" Style="{{StaticResource Fraco}}"/></DockPanel>
          <Border Background="#30000000" CornerRadius="7" Height="50"><Canvas x:Name="{n}" ClipToBounds="True"/></Border>
        </StackPanel>'''
def comp(p, img, extra, rot):
    return f'''        <Grid Grid.Row="1" Width="258" Height="160">{img}</Grid>
        <StackPanel Grid.Row="2" VerticalAlignment="Center">
          <TextBlock x:Name="{p}Temp" Text="--" FontSize="70" HorizontalAlignment="Center" Margin="14,-10,0,-6"/><TextBlock x:Name="{p}Leg" Text="uso agora" Style="{{StaticResource Leg}}" Margin="0,2,0,6" Visibility="Collapsed"/>
          <UniformGrid x:Name="{p}Nums" Columns="{extra}" Margin="0,4,0,0">
            <StackPanel x:Name="{p}ClockCx"><TextBlock x:Name="{p}Clock" Style="{{StaticResource Num}}"/><TextBlock Text="clock" Style="{{StaticResource Leg}}"/></StackPanel>
            <StackPanel x:Name="{p}UsoCx"><TextBlock x:Name="{p}Uso" Style="{{StaticResource Num}}"/><TextBlock Text="uso" Style="{{StaticResource Leg}}"/></StackPanel>
            <StackPanel x:Name="{p}WattsCx" ToolTip="{'Watts que o processador inteiro está puxando agora' if p=='Cpu' else 'Watts que a placa está puxando agora'}" Background="Transparent"><TextBlock x:Name="{p}Watts" Style="{{StaticResource Num}}"/><TextBlock Text="consumo" Style="{{StaticResource Leg}}"/></StackPanel>
          </UniformGrid>
          <Border x:Name="{p}AvisoCaixa" CornerRadius="7" Background="#40F24B3A" Margin="0,10,0,0" Padding="8,6" Visibility="Hidden"><TextBlock x:Name="{p}Aviso" FontSize="12.5" TextAlignment="Center" TextWrapping="Wrap"/></Border>
        </StackPanel>
''' + mini(p+'Mini', rot)
campo = lambda n, uni, auto: f'''<Border DockPanel.Dock="Right" Style="{{StaticResource Campo}}"><StackPanel Orientation="Horizontal"><TextBox x:Name="{n}" AutomationProperties.Name="{auto}"/><TextBlock x:Name="{n}Uni" Text="{uni}" Style="{{StaticResource Fraco}}" VerticalAlignment="Center" Margin="3,0,0,0"/></StackPanel></Border>'''
clock = f'''        <Grid Grid.Row="1" Width="258" Height="160"><Image x:Name="ArteClock"/>
          <StackPanel VerticalAlignment="Center" Margin="0,26,0,0"><TextBlock x:Name="ClockAgora" Text="--" FontSize="42" HorizontalAlignment="Center"/><TextBlock Text="GHz agora" Style="{{StaticResource Leg}}"/></StackPanel></Grid>
        <StackPanel Grid.Row="2" VerticalAlignment="Center">
          <DockPanel>{campo('ClockCampo','GHz','Clock máximo em GHz')}<TextBlock Text="Clock máximo" VerticalAlignment="Center" FontSize="15"/></DockPanel>
          <Slider x:Name="Clock" Minimum="1500" Maximum="4600" TickFrequency="100" SmallChange="100" LargeChange="100" Margin="0,8,0,2" AutomationProperties.Name="Clock máximo"/>
          <DockPanel><TextBlock Text="Livre" DockPanel.Dock="Right" FontSize="12" Style="{{StaticResource Fraco}}"/><TextBlock x:Name="ClockMin" Text="1,5" FontSize="12" Style="{{StaticResource Fraco}}"/></DockPanel>
          <TextBlock x:Name="ClockInfo" FontSize="12.5" TextWrapping="Wrap" Height="34" Margin="0,12,0,0" Style="{{StaticResource Fraco}}"/>
        </StackPanel>
''' + mini('ClockMini','Clock do processador')
vent = f'''        <Grid Grid.Row="1" Width="258" Height="160"><Image x:Name="ArteAro"/><Canvas><Border x:Name="HeliceGrande"/></Canvas><Image x:Name="ArteAroBrilho"/></Grid>
        <TextBlock x:Name="VentLeitura" Grid.Row="2" VerticalAlignment="Center" TextAlignment="Center" TextWrapping="Wrap" Style="{{StaticResource Fraco}}" Text="Aqui dá para ver a rotação. O controle ainda não foi testado neste modelo." Visibility="Collapsed"/>
        <StackPanel x:Name="VentControles" Grid.Row="2" VerticalAlignment="Center">
          <UniformGrid Columns="3" Margin="-2,0">
            <RadioButton x:Name="V0" GroupName="vent" Margin="2,0" ToolTip="A fábrica decide a velocidade"><StackPanel><TextBlock Text="&#xE713;" Style="{{StaticResource Ico}}" HorizontalAlignment="Center"/><TextBlock Text="Automática" FontSize="12" Margin="0,4,0,0"/></StackPanel></RadioButton>
            <RadioButton x:Name="V1" GroupName="vent" Margin="2,0" ToolTip="Vai ao máximo quando chegar na temperatura"><StackPanel><TextBlock Text="&#xE9CA;" Style="{{StaticResource Ico}}" HorizontalAlignment="Center"/><TextBlock Text="Por calor" FontSize="12" Margin="0,4,0,0"/></StackPanel></RadioButton>
            <RadioButton x:Name="V2" GroupName="vent" Margin="2,0" ToolTip="Você escolhe a velocidade"><StackPanel><TextBlock Text="&#xE72E;" Style="{{StaticResource Ico}}" HorizontalAlignment="Center"/><TextBlock Text="Fixa" FontSize="12" Margin="0,4,0,0"/></StackPanel></RadioButton>
          </UniformGrid>
          <Grid Height="72" Margin="0,10,0,0">
            <StackPanel x:Name="PainelLimite"><DockPanel>{campo('LimiteCampo','°C','Temperatura que acelera a ventoinha')}<TextBlock Text="Acelerar em" VerticalAlignment="Center" FontSize="15"/></DockPanel>
              <Slider x:Name="Limite" Minimum="55" Maximum="90" TickFrequency="1" SmallChange="1" LargeChange="5" Margin="0,8,0,0" AutomationProperties.Name="Temperatura que acelera a ventoinha"/></StackPanel>
            <StackPanel x:Name="PainelPct"><DockPanel>{campo('PctCampo','%','Velocidade da ventoinha em porcentagem')}<TextBlock Text="Velocidade" VerticalAlignment="Center" FontSize="15"/></DockPanel>
              <Slider x:Name="Pct" Minimum="40" Maximum="100" TickFrequency="1" SmallChange="1" LargeChange="5" Margin="0,8,0,0" AutomationProperties.Name="Velocidade da ventoinha"/></StackPanel>
          </Grid>
          <TextBlock x:Name="VentInfo" FontSize="12.5" TextWrapping="Wrap" Height="34" Style="{{StaticResource Fraco}}"/>
        </StackPanel>
''' + mini('VentMini','Rotação')
gpuimg = '<Image x:Name="ArteGpu"/><Canvas><Border x:Name="Helice0"/><Border x:Name="Helice1"/></Canvas><Image x:Name="ArteGpuBrilho"/>'
def modo(i, ic, n): return f'''<RadioButton x:Name="M{i}" GroupName="modo" Margin="6,0"><StackPanel Orientation="Horizontal"><TextBlock Text="{ic}" Style="{{StaticResource Ico}}" FontSize="19" Margin="0,0,10,0"/><TextBlock Text="{n}" FontSize="16" VerticalAlignment="Center"/></StackPanel></RadioButton>'''
def pos(i, t, tip): return f'''<RadioButton x:Name="P{i}" GroupName="pos" Margin="2,0" ToolTip="{tip}"><TextBlock Text="{t}" FontSize="{13 if len(t)>1 else 17}" Margin="5,0" VerticalAlignment="Center"/></RadioButton>'''
x = '''<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Width="985" Height="645" MinWidth="760" MinHeight="505" WindowStartupLocation="CenterScreen" Background="#161311" Foreground="#F3EDE6"
        FontFamily="Bahnschrift, Segoe UI" FontSize="14" UseLayoutRounding="True">
  <Window.Resources>
    <SolidColorBrush x:Key="Destaque" Color="#E8A33D"/>
    <Style x:Key="Fraco" TargetType="TextBlock"><Setter Property="Foreground" Value="#B3A89D"/></Style>
    <Style x:Key="Leg" TargetType="TextBlock"><Setter Property="Foreground" Value="#B3A89D"/><Setter Property="FontSize" Value="12"/><Setter Property="HorizontalAlignment" Value="Center"/></Style>
    <Style x:Key="Num" TargetType="TextBlock"><Setter Property="FontSize" Value="17"/><Setter Property="HorizontalAlignment" Value="Center"/></Style>
    <Style x:Key="Ico" TargetType="TextBlock"><Setter Property="FontFamily" Value="Segoe Fluent Icons, Segoe MDL2 Assets"/><Setter Property="FontSize" Value="17"/><Setter Property="VerticalAlignment" Value="Center"/></Style>
    <Style x:Key="Vidro" TargetType="Border">
      <Setter Property="CornerRadius" Value="16"/><Setter Property="Margin" Value="6,0"/><Setter Property="BorderThickness" Value="1"/>
      <Setter Property="Background"><Setter.Value><LinearGradientBrush StartPoint="0,0" EndPoint="0,1"><GradientStop Color="#2E2723" Offset="0"/><GradientStop Color="#221D1A" Offset=".4"/><GradientStop Color="#1E1917" Offset="1"/></LinearGradientBrush></Setter.Value></Setter>
      <Setter Property="BorderBrush"><Setter.Value><LinearGradientBrush StartPoint="0,0" EndPoint="0,1"><GradientStop Color="#50FFFFFF" Offset="0"/><GradientStop Color="#12FFFFFF" Offset=".3"/><GradientStop Color="#0CFFFFFF" Offset="1"/></LinearGradientBrush></Setter.Value></Setter>
    </Style>
    <Style x:Key="Campo" TargetType="Border"><Setter Property="Background" Value="#14100E"/><Setter Property="CornerRadius" Value="7"/><Setter Property="BorderThickness" Value="1"/><Setter Property="BorderBrush" Value="#5A4F47"/><Setter Property="Padding" Value="9,5"/>
      <Style.Triggers><Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter Property="BorderBrush" Value="{DynamicResource Destaque}"/></Trigger></Style.Triggers></Style>
    <Style TargetType="TextBox"><Setter Property="Background" Value="Transparent"/><Setter Property="BorderThickness" Value="0"/><Setter Property="Foreground" Value="#F3EDE6"/><Setter Property="CaretBrush" Value="#F3EDE6"/><Setter Property="FontSize" Value="17"/><Setter Property="MinWidth" Value="36"/><Setter Property="TextAlignment" Value="Right"/><Setter Property="Padding" Value="0"/><Setter Property="VerticalContentAlignment" Value="Center"/></Style>
    <Style TargetType="RadioButton">
      <Setter Property="Foreground" Value="#D6CCC1"/><Setter Property="Cursor" Value="Hand"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="RadioButton">
        <Grid><Border x:Name="b" Background="#2B2521" CornerRadius="10" BorderThickness="1" BorderBrush="#18FFFFFF"/>
          <Border x:Name="g" CornerRadius="9,9,16,16" Margin="2,2,2,0" VerticalAlignment="Top" Height="15" Opacity=".10"><Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint="0,1"><GradientStop Color="#FFFFFFFF" Offset="0"/><GradientStop Color="#20FFFFFF" Offset="1"/></LinearGradientBrush></Border.Background></Border>
          <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" Margin="4,8"/></Grid>
        <ControlTemplate.Triggers>
          <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#3A322D"/></Trigger>
          <Trigger Property="IsChecked" Value="True"><Setter TargetName="b" Property="Background" Value="{DynamicResource Destaque}"/><Setter TargetName="g" Property="Opacity" Value=".55"/><Setter Property="Foreground" Value="#161311"/></Trigger>
          <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="#F3EDE6"/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style TargetType="ScrollBar"><Setter Property="Width" Value="12"/><Setter Property="MinWidth" Value="12"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar"><Grid Background="Transparent" Margin="0,8,4,8"><Track x:Name="PART_Track" IsDirectionReversed="True">
        <Track.DecreaseRepeatButton><RepeatButton Focusable="False" Opacity="0" Command="ScrollBar.PageUpCommand"/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Focusable="False" Opacity="0" Command="ScrollBar.PageDownCommand"/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb"><Border x:Name="b" CornerRadius="4" Background="#5A4F47"/><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#8A7C71"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
    <Style TargetType="Button"><Setter Property="Foreground" Value="#F3EDE6"/><Setter Property="Cursor" Value="Hand"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button"><Border x:Name="b" Background="#2B2521" CornerRadius="9" Padding="12,8" BorderThickness="1" BorderBrush="#18FFFFFF"><ContentPresenter VerticalAlignment="Center"/></Border>
        <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#40372F"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="#F3EDE6"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
    <Style x:Key="Trilho" TargetType="RepeatButton"><Setter Property="Focusable" Value="False"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="RepeatButton"><Border Background="Transparent" Height="24"><Border Height="8" CornerRadius="4" Background="{TemplateBinding Background}"/></Border></ControlTemplate></Setter.Value></Setter></Style>
    <Style TargetType="Slider"><Setter Property="IsSnapToTickEnabled" Value="True"/><Setter Property="IsMoveToPointEnabled" Value="True"/><Setter Property="Cursor" Value="Hand"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Slider"><Track x:Name="PART_Track" Height="24">
        <Track.DecreaseRepeatButton><RepeatButton Style="{StaticResource Trilho}" Background="{DynamicResource Destaque}" Command="Slider.DecreaseLarge"/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Style="{StaticResource Trilho}" Background="#14100E" Command="Slider.IncreaseLarge"/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb"><Ellipse Width="22" Height="22"><Ellipse.Fill><LinearGradientBrush StartPoint="0,0" EndPoint="0,1"><GradientStop Color="#FFFFFF" Offset="0"/><GradientStop Color="#D8CFC8" Offset=".5"/><GradientStop Color="#A79C95" Offset=".54"/><GradientStop Color="#EDE6E1" Offset="1"/></LinearGradientBrush></Ellipse.Fill></Ellipse></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>
  </Window.Resources>
  <Viewbox><Grid x:Name="Tela" Width="1224" Height="762">
    <Grid Margin="10,12,10,12">
    <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/><RowDefinition Height="*"/><RowDefinition Height="150"/></Grid.RowDefinitions>
    <DockPanel Margin="6,0,6,12" LastChildFill="False">
      <Image x:Name="Logo" Width="30" Height="30" Margin="0,0,10,0" VerticalAlignment="Center"/>
      <TextBlock x:Name="Nome" FontSize="22" VerticalAlignment="Center"/>
      <Border x:Name="Carregador" Margin="16,0,0,0" Padding="9,5,11,5" CornerRadius="9" Background="#211C19" BorderThickness="1" VerticalAlignment="Center" Visibility="Collapsed"><StackPanel Orientation="Horizontal"><TextBlock x:Name="CarregadorIco" Style="{StaticResource Ico}" FontSize="18" Margin="0,0,8,0"/><TextBlock x:Name="CarregadorTexto" FontSize="13" VerticalAlignment="Center"/></StackPanel></Border>
      <Button x:Name="Novidade" Margin="14,0,0,0" Visibility="Collapsed"><StackPanel Orientation="Horizontal"><TextBlock Text="&#xE896;" Style="{StaticResource Ico}" FontSize="14" Margin="0,0,7,0" Foreground="{DynamicResource Destaque}"/><TextBlock x:Name="NovidadeTexto" FontSize="13"/></StackPanel></Button>
      <TextBlock x:Name="Aviso" FontSize="13" Margin="14,3,0,0" MaxWidth="345" TextTrimming="CharacterEllipsis" VerticalAlignment="Center" Style="{StaticResource Fraco}"/>
      <Button x:Name="Sair" DockPanel.Dock="Right" ToolTip="Fecha o programa e devolve clock e ventoinhas ao que eram"><StackPanel Orientation="Horizontal"><TextBlock Text="&#xE7E8;" Style="{StaticResource Ico}" FontSize="14" Margin="0,0,7,0"/><TextBlock Text="Sair" FontSize="13"/></StackPanel></Button>
      <Button x:Name="AbrirOpcoes" DockPanel.Dock="Right" Margin="0,0,8,0" ToolTip="Idioma, início com o Windows, atalho e registros"><StackPanel Orientation="Horizontal"><TextBlock Text="&#xE713;" Style="{StaticResource Ico}" FontSize="15" Margin="0,0,7,0"/><TextBlock Text="Opções" FontSize="13"/></StackPanel></Button>
      <Button x:Name="AbrirSistema" DockPanel.Dock="Right" Margin="0,0,8,0" ToolTip="Peças e versões deste computador" AutomationProperties.Name="Informações do sistema"><StackPanel Orientation="Horizontal"><TextBlock Text="&#xE946;" Style="{StaticResource Ico}" FontSize="15" Margin="0,0,7,0"/><TextBlock Text="Sistema" FontSize="13"/></StackPanel></Button>
      <Button x:Name="AbrirRecursos" DockPanel.Dock="Right" Margin="0,0,8,0" ToolTip="Escolha o que aparece por cima do jogo"><StackPanel Orientation="Horizontal"><TextBlock Text="&#xE9D9;" Style="{StaticResource Ico}" FontSize="15" Margin="0,0,7,0"/><TextBlock Text="Monitorar recursos" FontSize="13"/><Ellipse x:Name="LuzRecursos" Width="8" Height="8" Margin="9,1,0,0" Fill="{DynamicResource Destaque}" Visibility="Collapsed"/></StackPanel></Button>
    </DockPanel>
    <Grid Grid.Row="1" Margin="0,0,0,12"><UniformGrid Columns="4" Height="50">''' + modo(0,'&#xE708;','Silencioso')+modo(1,'&#xE9E9;','Equilíbrio')+modo(2,'&#xE7FC;','Jogo')+modo(3,'&#xECAD;','Fritadeira') + '''</UniformGrid></Grid>
    <Grid x:Name="Colunas" Grid.Row="2"><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition/><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions>''' + \
 col(0,'ColCpu','&#xE950;','Processador', comp('Cpu','<Image x:Name="ArteCpu"/>',3,'Uso do processador')) + \
 col(1,'ColGpu','&#xE7F4;','Placa de vídeo', comp('Gpu',gpuimg,3,'Uso da placa')) + \
 col(2,'ColClock','&#xEC4A;','Clock', clock) + col(3,'ColVent','&#xE9F5;','Ventoinhas', vent) + '''
    </Grid>
    <Grid Grid.Row="3" Margin="0,12,0,0"><Grid.ColumnDefinitions><ColumnDefinition Width="2*"/><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions>
      <Border Style="{StaticResource Vidro}"><DockPanel Margin="16,10,16,12">
        <DockPanel DockPanel.Dock="Top" Margin="0,0,0,12"><StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
            <Rectangle x:Name="CorCpu" Width="16" Height="4" RadiusX="2" RadiusY="2" VerticalAlignment="Center" Margin="0,0,6,0"/><TextBlock Text="Processador" FontSize="12" Style="{StaticResource Fraco}" Margin="0,0,14,0"/>
            <Rectangle x:Name="CorGpu" Fill="#4DA6FF" Width="16" Height="4" RadiusX="2" RadiusY="2" VerticalAlignment="Center" Margin="0,0,6,0"/><TextBlock x:Name="GraficoLegGpu" Text="Placa de vídeo" FontSize="12" Style="{StaticResource Fraco}"/></StackPanel>
          <TextBlock x:Name="GraficoTitulo" Text="Temperatura nos últimos 2 minutos"/></DockPanel>
        <Grid DockPanel.Dock="Right" Margin="14,0,0,0" VerticalAlignment="Center"><Grid.ColumnDefinitions><ColumnDefinition Width="24"/><ColumnDefinition Width="40"/><ColumnDefinition Width="46"/></Grid.ColumnDefinitions><Grid.RowDefinitions><RowDefinition/><RowDefinition/><RowDefinition/></Grid.RowDefinitions>
          <TextBlock Grid.Column="1" Text="Pico" FontSize="11.5" HorizontalAlignment="Right" Style="{StaticResource Fraco}"/><TextBlock Grid.Column="2" Text="Mínima" FontSize="11.5" HorizontalAlignment="Right" Style="{StaticResource Fraco}"/>
          <Rectangle x:Name="CorCpu2" Grid.Row="1" Width="16" Height="4" RadiusX="2" RadiusY="2" HorizontalAlignment="Left"/><TextBlock x:Name="PicoCpu" Grid.Row="1" Grid.Column="1" FontSize="17" Margin="0,5,0,4" HorizontalAlignment="Right"/><TextBlock x:Name="MenorCpu" Grid.Row="1" Grid.Column="2" FontSize="14" VerticalAlignment="Center" HorizontalAlignment="Right" Style="{StaticResource Fraco}"/>
          <Rectangle x:Name="CorGpu2" Fill="#4DA6FF" Grid.Row="2" Width="16" Height="4" RadiusX="2" RadiusY="2" HorizontalAlignment="Left"/><TextBlock x:Name="PicoGpu" Grid.Row="2" Grid.Column="1" FontSize="17" HorizontalAlignment="Right"/><TextBlock x:Name="MenorGpu" Grid.Row="2" Grid.Column="2" FontSize="14" VerticalAlignment="Center" HorizontalAlignment="Right" Style="{StaticResource Fraco}"/></Grid>
        <Canvas x:Name="GraficoNumeros" DockPanel.Dock="Left" Width="28" Margin="0,0,7,0"/>
        <Border Background="#30000000" CornerRadius="8"><Grid><Canvas x:Name="Grafico" ClipToBounds="True"/><Canvas x:Name="GraficoRegua"/></Grid></Border></DockPanel></Border>
      <Border Grid.Column="1" Style="{StaticResource Vidro}"><StackPanel Margin="16,11,16,0"><TextBlock Text="Memória" Margin="0,0,0,11"/><StackPanel Margin="0,0,0,11"><DockPanel Margin="0,0,0,5"><TextBlock x:Name="RamVal" DockPanel.Dock="Right" FontSize="12.5"/><TextBlock Text="RAM" FontSize="12.5" Style="{StaticResource Fraco}"/></DockPanel><Border x:Name="RamFundo" Height="6" CornerRadius="3" Background="#14100E"><Border x:Name="RamBarra" HorizontalAlignment="Left" CornerRadius="3" Background="#4DA6FF" Width="0"/></Border></StackPanel><StackPanel x:Name="VramCx" Margin="0,0,0,11"><DockPanel Margin="0,0,0,5"><TextBlock x:Name="VramVal" DockPanel.Dock="Right" FontSize="12.5"/><TextBlock Text="Placa de vídeo (VRAM)" FontSize="12.5" Style="{StaticResource Fraco}"/></DockPanel><Border x:Name="VramFundo" Height="6" CornerRadius="3" Background="#14100E"><Border x:Name="VramBarra" HorizontalAlignment="Left" CornerRadius="3" Background="#4DA6FF" Width="0"/></Border></StackPanel></StackPanel></Border>
      <Border Grid.Column="2" Style="{StaticResource Vidro}"><DockPanel Margin="16,8,12,10">
        <DockPanel DockPanel.Dock="Top" Margin="0,0,0,4"><Button x:Name="Pasta" DockPanel.Dock="Right" Padding="0" ToolTip="Abre a pasta com os registros de cada dia"><TextBlock Text="Abrir registros" FontSize="12"/></Button><TextBlock Text="Avisos" VerticalAlignment="Center"/></DockPanel>
        <TextBlock x:Name="Eventos" FontSize="12.5" TextWrapping="Wrap" LineHeight="18" Style="{StaticResource Fraco}"/></DockPanel></Border>
    </Grid></Grid>
  </Grid></Viewbox>
</Window>'''

# ---- janelas pequenas: mesmos estilos do painel
estilos = x[x.index('  <Window.Resources>')+len('  <Window.Resources>'):x.index('  </Window.Resources>')]
estilos += """    <Style TargetType="CheckBox"><Setter Property="Foreground" Value="#F3EDE6"/><Setter Property="Cursor" Value="Hand"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/><Setter Property="Margin" Value="0,4"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="CheckBox"><StackPanel Orientation="Horizontal" Background="Transparent"><Border x:Name="q" Width="19" Height="19" CornerRadius="5" Background="#14100E" BorderBrush="#7A6D63" BorderThickness="1"><TextBlock x:Name="v" Text="&#xE73E;" FontFamily="Segoe Fluent Icons, Segoe MDL2 Assets" FontSize="13" Foreground="#161311" HorizontalAlignment="Center" VerticalAlignment="Center" Visibility="Hidden"/></Border><ContentPresenter Margin="9,0,0,0" VerticalAlignment="Center"/></StackPanel>
        <ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="q" Property="Background" Value="{DynamicResource Destaque}"/><Setter TargetName="q" Property="BorderBrush" Value="{DynamicResource Destaque}"/><Setter TargetName="v" Property="Visibility" Value="Visible"/></Trigger><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="q" Property="BorderBrush" Value="#F3EDE6"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="q" Property="BorderBrush" Value="#F3EDE6"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
"""
def janela(tit, larg, alt, corpo): return f'''<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Title="{tit}" Width="{larg}" {alt} ResizeMode="NoResize" ShowInTaskbar="False" WindowStartupLocation="CenterOwner" Background="#161311" Foreground="#F3EDE6" FontFamily="Bahnschrift, Segoe UI" FontSize="14" UseLayoutRounding="True">
  <Window.Resources>{estilos}  </Window.Resources>
{corpo}
</Window>'''
def caixa(i, n): return f'<CheckBox x:Name="R{i}" Content="{n}"/>'
def grupo(t, its, col): return f'<StackPanel Grid.Column="{col}"><TextBlock Text="{t}" Margin="0,0,0,5" Style="{{StaticResource Fraco}}" FontSize="13"/>' + ''.join(caixa(i,n) for i,n in its) + '</StackPanel>'
R = lambda w,h,m='0',o=1: f'<Rectangle Width="{w}" Height="{h}" Margin="{m}" RadiusX="1.5" RadiusY="1.5" Opacity="{o}" Fill="{{Binding Foreground, RelativeSource={{RelativeSource AncestorType=RadioButton}}}}"/>'
des = ['<StackPanel VerticalAlignment="Center">'+''.join(R(20,4,'0,2',o) for o in (1,.55,1,.55,1,.55))+'</StackPanel>',
       '<StackPanel Orientation="Horizontal" VerticalAlignment="Center">'+''.join(R(w,6,'2,0',o) for w,o in ((10,1),(20,.55),(10,1),(20,.55),(10,1)))+'</StackPanel>',
       '<StackPanel VerticalAlignment="Center">'+('<StackPanel Orientation="Horizontal" Margin="0,2">'+R(12,5,'0,0,4,0')+R(12,5,'0,0,4,0',.55)+R(12,5,'0',.55)+'</StackPanel>'+'<Polyline Points="0,10 8,4 16,8 26,1 34,6 44,3" StrokeThickness="2" Margin="0,2,0,3" Stroke="{Binding Foreground, RelativeSource={RelativeSource AncestorType=RadioButton}}"/>')*2+'</StackPanel>']
def formato(i,n,tip): return f'<RadioButton x:Name="F{i}" GroupName="formato" Margin="3,0" ToolTip="{tip}"><StackPanel Width="140"><Grid Height="52" HorizontalAlignment="Center">{des[i]}</Grid><TextBlock Text="{n}" HorizontalAlignment="Center" Margin="0,4,0,1"/></StackPanel></RadioButton>'
def tam(i,n): return f'<RadioButton x:Name="T{i}" GroupName="tamanho" Margin="3,0"><TextBlock Text="{n}" FontSize="13"/></RadioButton>'
def n144(c, m='0'): return f'<TextBlock Text="144" FontSize="{c}" FontWeight="SemiBold" Margin="{m}"/>'
def uni(t, m): return f'<TextBlock Text="{t}" FontSize="9" Margin="{m}"/>'
linha = '<StackPanel Orientation="Horizontal" HorizontalAlignment="Center" VerticalAlignment="Center">%s</StackPanel>'
amostra = [linha % (uni('FPS','0,2,6,0')+n144(13)), linha % (n144(33)+uni('FPS','4,21,0,0')),
           '<StackPanel VerticalAlignment="Center">'+linha % (n144(18)+uni('FPS','2,2,7,0')+'<TextBlock Text="6,9" FontSize="18" FontWeight="SemiBold"/>'+uni('ms','2,2,0,0'))+'<Polyline Points="0,9 14,5 28,8 44,2 58,6 76,3" StrokeThickness="2" HorizontalAlignment="Center" Margin="0,2,0,0" Stroke="{Binding Foreground, RelativeSource={RelativeSource AncestorType=RadioButton}}"/></StackPanel>',
           '<Grid HorizontalAlignment="Center" VerticalAlignment="Center">'+''.join(f'<TextBlock Text="144" FontSize="33" FontWeight="SemiBold" Foreground="Black" Margin="{a},{b},{-a},{-b}"/>' for a,b in ((-2,0),(2,0),(0,-2),(0,2),(-1.5,-1.5),(1.5,1.5),(-1.5,1.5),(1.5,-1.5)))+'<TextBlock Text="144" FontSize="33" FontWeight="SemiBold" Foreground="White"/></Grid>']
def estilo(i,n,tip): return f'<RadioButton x:Name="S{i}" GroupName="estilofps" Margin="3,0" ToolTip="{tip}"><StackPanel Width="106"><Grid Height="44">{amostra[i]}</Grid><TextBlock Text="{n}" FontSize="13" HorizontalAlignment="Center" Margin="0,2,0,1"/></StackPanel></RadioButton>'
tit = lambda t, m='0,14,0,7': f'<TextBlock Text="{t}" FontSize="16" Margin="{m}"/>'
rec = janela('Monitorar recursos', 600, 'SizeToContent="Height"', f"""  <ScrollViewer VerticalScrollBarVisibility="Auto"><StackPanel Margin="22,16,22,18">
    <DockPanel><Button x:Name="SoFps" DockPanel.Dock="Right" Margin="14,0,0,0" ToolTip="Deixa só o FPS na tela. Clique de novo para voltar os outros"><TextBlock x:Name="SoFpsTexto" Text="Só o FPS" FontSize="13"/></Button>{caixa('Mostrar','Mostrar na tela').replace('x:Name="RMostrar"','x:Name="Mostrar" DockPanel.Dock="Right" VerticalAlignment="Center"')}{tit('Escolha o que monitorar','0').replace('/>',' VerticalAlignment="Center"/>')}</DockPanel>
    <Border Background="#211C19" CornerRadius="12" Padding="16,12,10,10" Margin="0,10,0,0"><Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions>
      {grupo('Processador',[(0,'Temperatura'),(1,'Uso'),(2,'Clock'),(3,'Consumo (W)')],0)}{grupo('Vídeo',[(4,'Temperatura'),(5,'Uso'),(6,'Clock'),(7,'Consumo (W)'),(8,'Memória (VRAM)')],1)}{grupo('Jogo e sistema',[(11,'FPS'),(12,'FPS 1% baixo'),(9,'Memória RAM'),(10,'Ventoinhas')],2)}</Grid></Border>
    {tit('Formato')}<UniformGrid Rows="1" Margin="-3,0">{formato(0,'Coluna','Fininha, em pé, no canto')}{formato(1,'Faixa','Uma linha só, deitada')}{formato(2,'Painel','Maior, com gráficos')}</UniformGrid>
    {tit('Estilo do FPS')}<UniformGrid Rows="1" Margin="-3,0">{estilo(0,'Normal','Junto dos outros dados, do mesmo tamanho')}{estilo(1,'Grande','Número quatro vezes maior, embaixo dos dados')}{estilo(2,'Completo','FPS, tempo de cada quadro e gráfico')}{estilo(3,'Contorno','Grande e sem caixa atrás, bom para gravar')}</UniformGrid>
    <Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="18"/><ColumnDefinition Width="1.2*"/></Grid.ColumnDefinitions>
      <StackPanel>{tit('Tamanho')}<UniformGrid Rows="1" Margin="-3,0">{tam(0,'Pequeno')}{tam(1,'Médio')}{tam(2,'Grande')}</UniformGrid></StackPanel>
      <StackPanel Grid.Column="2">{tit('Posição')}<UniformGrid Rows="1" Margin="-2,0">{pos(1,'↖','Canto de cima, à esquerda')}{pos(2,'↗','Canto de cima, à direita')}{pos(3,'↙','Canto de baixo, à esquerda')}{pos(4,'↘','Canto de baixo, à direita')}{pos(5,'Livre ','Arraste para onde quiser. Trava quando você fecha o painel').replace('Margin="5,0"','')}</UniformGrid></StackPanel></Grid>
    <TextBlock x:Name="Dica" TextWrapping="Wrap" FontSize="12.5" Style="{{StaticResource Fraco}}" Margin="0,16,0,0" Height="34"/>
  </StackPanel></ScrollViewer>""")
abas = ['Processador','Placa-mãe','Memória','Vídeo','Discos','Windows']
sis = janela('Informações do sistema', 600, 'Height="470"', '  <DockPanel Margin="16,14,16,14"><UniformGrid DockPanel.Dock="Top" Rows="1" Margin="-2,0">'+''.join(f'<RadioButton x:Name="A{i}" GroupName="aba" Margin="2,0"><TextBlock Text="{n}" FontSize="12.5"/></RadioButton>' for i,n in enumerate(abas))+"""</UniformGrid>
    <DockPanel DockPanel.Dock="Bottom" LastChildFill="False" Margin="0,12,0,0"><Button x:Name="Copiar"><TextBlock x:Name="CopiarTexto" Text="Copiar tudo" FontSize="13"/></Button><Button x:Name="CpuZ" DockPanel.Dock="Right" ToolTip="Abre o CPU-Z instalado neste computador"><TextBlock Text="Abrir CPU-Z" FontSize="13"/></Button></DockPanel>
    <Border Background="#211C19" CornerRadius="12" Margin="0,12,0,0"><ScrollViewer VerticalScrollBarVisibility="Auto" Padding="16,12"><StackPanel x:Name="Linhas"/></ScrollViewer></Border></DockPanel>""")
def opt(n, t): return f'<CheckBox x:Name="{n}" Content="{t}"/>'
def esc(g, n, t): return f'<RadioButton x:Name="{n}" GroupName="{g}" Margin="3,0"><TextBlock Text="{t}" FontSize="13"/></RadioButton>'
erro = lambda n, t: f'<TextBlock x:Name="{n}" Text="{t}" FontSize="12.5" Foreground="#FF8A7A" TextWrapping="Wrap" Margin="0,5,0,0" Visibility="Collapsed"/>'
opc = janela('Opções', 480, 'SizeToContent="Height"', f"""  <ScrollViewer VerticalScrollBarVisibility="Auto"><StackPanel Margin="22,16,22,18">
    {tit('Idioma','0,0,0,7')}<UniformGrid Rows="1" Margin="-3,0">{esc('idioma','L0','Português')}{esc('idioma','L1','English')}</UniformGrid>
    {tit('Ao iniciar','0,16,0,4')}{opt('OpInicio','Iniciar com o Windows')}{erro('ErroInicio','O Windows não aceitou. Tente de novo.')}{opt('OpMinimizado','Iniciar minimizado, ao lado do relógio')}
    {tit('Ao fechar no X','0,14,0,4')}{opt('OpBandeja','Continuar ligado ao lado do relógio')}
    {tit('Atalho para mostrar os dados na tela','0,14,0,7')}<UniformGrid Rows="1" Margin="-3,0">{esc('atalho','K0','Ctrl + Shift + F10')}{esc('atalho','K1','Ctrl + Shift + F9')}{esc('atalho','K2','Desligado')}</UniformGrid>{erro('ErroAtalho','Outro programa já usa este atalho. Escolha outro.')}
    {tit('Durante o jogo','0,16,0,4')}{opt('OpLeve','Modo leve com jogo em tela cheia')}<TextBlock Text="Pausa FPS, planilha, gráficos e dados na tela para não pesar. O clock e a ventoinha do modo escolhido continuam valendo." FontSize="12.5" TextWrapping="Wrap" Style="{{StaticResource Fraco}}" Margin="0,4,0,0"/>
    {tit('Registros e avisos','0,16,0,4')}{opt('OpGravar','Gravar uma planilha por dia (guarda 30 dias)')}{opt('OpAvisar','Avisar no Windows quando o calor frear o desempenho')}
    {tit('Atualização','0,16,0,4')}{opt('OpAtualizar','Atualizar sozinho quando sair versão nova')}<TextBlock Text="Só consulta a página do programa no GitHub. Não atualiza com jogo em tela cheia." FontSize="12.5" TextWrapping="Wrap" Style="{{StaticResource Fraco}}" Margin="0,4,0,0"/>
    <DockPanel Margin="0,16,0,0"><Button x:Name="AbrirSobre" DockPanel.Dock="Right"><TextBlock Text="Sobre" FontSize="13"/></Button><TextBlock x:Name="OpVersao" FontSize="12.5" Style="{{StaticResource Fraco}}" VerticalAlignment="Center"/></DockPanel>
  </StackPanel></ScrollViewer>""")
sob = janela('Sobre', 440, 'SizeToContent="Height"', '''  <StackPanel Margin="26,24,26,22">
    <StackPanel Orientation="Horizontal"><Image x:Name="SobreLogo" Width="72" Height="72"/><StackPanel Margin="18,0,0,0" VerticalAlignment="Center"><TextBlock Text="ThermoDeck" FontSize="27"/><TextBlock x:Name="SobreVersao" FontSize="13" Style="{StaticResource Fraco}"/></StackPanel></StackPanel>
    <TextBlock Text="Temperatura, clock, consumo, ventoinhas e FPS." TextWrapping="Wrap" Margin="0,18,0,0"/>
    <Border Background="#211C19" CornerRadius="12" Padding="18,14,18,16" Margin="0,18,0,0"><StackPanel><TextBlock Text="Criado por" FontSize="12.5" Style="{StaticResource Fraco}"/><TextBlock x:Name="Autor" FontSize="19" Margin="0,3,0,0"><Run Text="Lucas Wendesson | Studio Vouves"/></TextBlock><TextBlock x:Name="Cargos" FontSize="13" Margin="0,5,0,0" Style="{StaticResource Fraco}"><Run Text="Web Designer | Editor | UX/UI"/></TextBlock></StackPanel></Border>
    <DockPanel Margin="0,18,0,0"><Button x:Name="Procurar" DockPanel.Dock="Right" Margin="12,0,0,0"><TextBlock x:Name="ProcurarTexto" FontSize="13"/></Button><TextBlock x:Name="SobreEstado" FontSize="13" TextWrapping="Wrap" VerticalAlignment="Center"/></DockPanel>
    <Button x:Name="Site" HorizontalAlignment="Left" Margin="0,14,0,0"><TextBlock Text="Ver no GitHub" FontSize="13"/></Button>
  </StackPanel>''')
inst = janela('Instalador do ThermoDeck', 560, 'Height="400"', """  <Grid Background="#161311"><DockPanel Margin="30,26,30,24">
    <StackPanel DockPanel.Dock="Top" Orientation="Horizontal"><Image x:Name="Logo" Width="60" Height="60"/><StackPanel Margin="16,0,0,0" VerticalAlignment="Center"><TextBlock Text="ThermoDeck" FontSize="27"/><TextBlock x:Name="Versao" FontSize="13" Style="{StaticResource Fraco}"/></StackPanel></StackPanel>
    <DockPanel DockPanel.Dock="Bottom" LastChildFill="False"><Button x:Name="Acao" DockPanel.Dock="Right" IsDefault="True" Margin="10,0,0,0" MinWidth="130" Cursor="Hand"><Button.Template><ControlTemplate TargetType="Button"><Border x:Name="b" CornerRadius="9" Background="{DynamicResource Destaque}" BorderThickness="1.5" BorderBrush="Transparent" Padding="18,9"><ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="#F3EDE6"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="#F3EDE6"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".45"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Button.Template><TextBlock x:Name="AcaoTexto" FontSize="15" Foreground="#161311" TextAlignment="Center"/></Button><Button x:Name="Fechar" DockPanel.Dock="Right" IsCancel="True"><TextBlock x:Name="FecharTexto" Text="Cancelar" FontSize="15"/></Button></DockPanel>
    <TextBlock x:Name="Estado" DockPanel.Dock="Bottom" TextWrapping="Wrap" Margin="0,0,0,14" FontSize="13.5"/>
    <StackPanel Margin="0,20,0,0"><TextBlock x:Name="Frase" TextWrapping="Wrap" FontSize="15" LineHeight="22"/>
      <StackPanel x:Name="Onde" Margin="0,18,0,0"><TextBlock Text="Pasta" FontSize="13" Margin="0,0,0,5" Style="{StaticResource Fraco}"/><DockPanel><Button x:Name="Escolher" DockPanel.Dock="Right" Margin="8,0,0,0"><TextBlock Text="Mudar" FontSize="13"/></Button><Border Background="#14100E" CornerRadius="8" BorderBrush="#4A4039" BorderThickness="1"><TextBox x:Name="Caminho" IsReadOnly="True" Background="Transparent" BorderThickness="0" Foreground="#F3EDE6" VerticalAlignment="Center" HorizontalAlignment="Stretch" TextAlignment="Left" MinWidth="0" Width="Auto" Margin="10,0" FontSize="13.5"/></Border></DockPanel>
        <CheckBox x:Name="NaMesa" Content="Criar atalho na área de trabalho" Margin="0,14,0,0"/></StackPanel>
      <CheckBox x:Name="Apagar" Content="Apagar também minhas configurações e registros" Margin="0,18,0,0"/></StackPanel></DockPanel></Grid>""")
import xml.dom.minidom
for nome, t in (('Janela',x),('Recursos',rec),('Sistema',sis),('Opcoes',opc),('Sobre',sob),('Instalador',inst)):
    xml.dom.minidom.parseString(t.encode()); open(nome+'.xaml','w',encoding='utf-8').write(t)
print('xaml ok')
